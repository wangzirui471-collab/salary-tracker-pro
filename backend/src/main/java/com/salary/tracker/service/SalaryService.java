package com.salary.tracker.service;

import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.SerializationFeature;
import com.salary.tracker.model.SalaryConfig;
import com.salary.tracker.model.SalaryConfig.CheckInRecord;
import com.salary.tracker.model.SalaryConfig.TimeSlot;
import jakarta.annotation.PostConstruct;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.core.io.ClassPathResource;
import org.springframework.stereotype.Service;

import java.io.BufferedReader;
import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.nio.charset.Charset;
import java.nio.file.AtomicMoveNotSupportedException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import java.time.DayOfWeek;
import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.time.temporal.ChronoUnit;
import java.time.temporal.TemporalAdjusters;
import java.util.*;
import java.util.concurrent.TimeUnit;

@Service
public class SalaryService {

    private static final Logger log = LoggerFactory.getLogger(SalaryService.class);
    public static final ZoneId BEIJING_ZONE = ZoneId.of("Asia/Shanghai");
    private static final DateTimeFormatter DATE_FMT = DateTimeFormatter.ofPattern("yyyy-MM-dd");
    private static final DateTimeFormatter TIME_FMT = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
    private static final DateTimeFormatter FILE_TS_FMT = DateTimeFormatter.ofPattern("yyyyMMddHHmmss");

    private final ObjectMapper objectMapper = new ObjectMapper()
            .enable(SerializationFeature.INDENT_OUTPUT)
            .configure(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES, false);

    private final File storageFile;
    private final File backupFile;
    private final File legacyStorageFile;
    private final Set<String> cnHolidays = new HashSet<>();
    private final Set<String> cnMakeups = new HashSet<>();

    private String lastSavedAt = "";
    private SalaryConfig config;

    @Autowired
    public SalaryService() {
        this(resolveStorageFile(), new File("data/salary-config.json"));
    }

    SalaryService(File storageFile, File legacyStorageFile) {
        this.storageFile = storageFile;
        this.backupFile = new File(storageFile.getAbsolutePath() + ".bak");
        this.legacyStorageFile = legacyStorageFile;
    }

    private static File resolveStorageFile() {
        String envDir = System.getenv("SALARY_DATA_DIR");
        if (envDir != null && !envDir.isBlank()) {
            return new File(envDir.trim(), "salary-config.json");
        }
        String os = System.getProperty("os.name", "").toLowerCase(Locale.ROOT);
        if (os.contains("win")) {
            String regDocs = queryWindowsMyDocuments();
            if (regDocs != null && !regDocs.isBlank()) {
                File docsDir = new File(regDocs.trim());
                if (docsDir.isDirectory()) {
                    return new File(new File(docsDir, "实时工资看板数据"), "salary-config.json");
                }
            }
        }
        return new File(new File(new File(System.getProperty("user.home"), "Documents"), "实时工资看板数据"), "salary-config.json");
    }

    private static String queryWindowsMyDocuments() {
        try {
            Process p = new ProcessBuilder("reg", "query",
                    "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\User Shell Folders",
                    "/v", "Personal").redirectErrorStream(true).start();
            List<String> lines = new ArrayList<>();
            try (BufferedReader br = new BufferedReader(new InputStreamReader(p.getInputStream(), Charset.defaultCharset()))) {
                String line;
                while ((line = br.readLine()) != null) {
                    lines.add(line);
                }
            }
            p.waitFor(2, TimeUnit.SECONDS);
            for (String line : lines) {
                int idx = line.indexOf("REG_EXPAND_SZ");
                int len = "REG_EXPAND_SZ".length();
                if (idx < 0) {
                    idx = line.indexOf("REG_SZ");
                    len = "REG_SZ".length();
                }
                if (idx >= 0) {
                    String raw = line.substring(idx + len).trim();
                    String userHome = System.getProperty("user.home", "");
                    raw = raw.replace("%USERPROFILE%", userHome).replace("%userprofile%", userHome);
                    return raw;
                }
            }
        } catch (Exception e) {
            log.debug("读取 Windows 我的文档注册表路径失败，将回退默认用户目录: {}", e.getMessage());
        }
        return null;
    }

    private void loadSharedHolidays() {
        cnHolidays.clear();
        cnMakeups.clear();
        try {
            ClassPathResource res = new ClassPathResource("shared/cn-holidays.json");
            try (InputStream is = res.getInputStream()) {
                JsonNode root = objectMapper.readTree(is);
                JsonNode holidaysNode = root.get("holidays");
                if (holidaysNode != null && holidaysNode.isObject()) {
                    holidaysNode.fieldNames().forEachRemaining(cnHolidays::add);
                }
                JsonNode makeupsNode = root.get("makeups");
                if (makeupsNode != null && makeupsNode.isObject()) {
                    makeupsNode.fieldNames().forEachRemaining(cnMakeups::add);
                }
            }
        } catch (Exception e) {
            log.warn("加载共享节假日文件 shared/cn-holidays.json 失败: {}", e.getMessage());
        }
    }

    @PostConstruct
    public synchronized void init() {
        loadSharedHolidays();

        if (storageFile.exists()) {
            try {
                config = objectMapper.readValue(storageFile, SalaryConfig.class);
                ensureDefaults(config);
                lastSavedAt = ZonedDateTime.ofInstant(Instant.ofEpochMilli(storageFile.lastModified()), BEIJING_ZONE).format(TIME_FMT);
                return;
            } catch (IOException e) {
                log.error("主配置文件解析失败，将保留坏文件并尝试从 .bak 备份恢复: {}", e.getMessage(), e);
                quarantineCorruptFile(storageFile);
            }
        }

        if (backupFile.exists()) {
            try {
                config = objectMapper.readValue(backupFile, SalaryConfig.class);
                ensureDefaults(config);
                save();
                log.info("已成功从备份文件 {} 自动恢复配置", backupFile.getName());
                return;
            } catch (IOException e) {
                log.warn("备份文件 {} 也已损坏，继续尝试兼容旧路径: {}", backupFile.getName(), e.getMessage());
            }
        }

        if (legacyStorageFile != null && legacyStorageFile.exists()) {
            try {
                config = objectMapper.readValue(legacyStorageFile, SalaryConfig.class);
                ensureDefaults(config);
                save();
                return;
            } catch (IOException e) {
                log.warn("旧版配置文件 {} 读取失败: {}", legacyStorageFile.getAbsolutePath(), e.getMessage());
            }
        }

        config = createDefaultConfig();
        save();
    }

    private void quarantineCorruptFile(File corruptSource) {
        try {
            String ts = ZonedDateTime.now(BEIJING_ZONE).format(FILE_TS_FMT);
            String baseName = corruptSource.getName().replace(".json", "");
            File quarantine = new File(corruptSource.getParentFile(), baseName + ".corrupt-" + ts + ".json");
            Files.move(corruptSource.toPath(), quarantine.toPath(), StandardCopyOption.REPLACE_EXISTING);
            log.warn("已将损坏的主配置安全保留至 {}", quarantine.getAbsolutePath());
        } catch (Exception e) {
            log.error("隔离损坏配置文件失败: {}", e.getMessage(), e);
        }
    }

    public synchronized Map<String, Object> reloadFromDisk() {
        if (storageFile.exists()) {
            try {
                config = objectMapper.readValue(storageFile, SalaryConfig.class);
                ensureDefaults(config);
                lastSavedAt = ZonedDateTime.ofInstant(Instant.ofEpochMilli(storageFile.lastModified()), BEIJING_ZONE).format(TIME_FMT);
            } catch (IOException e) {
                throw new RuntimeException("从本地文件读取失败: " + e.getMessage(), e);
            }
        }
        return getStatePayload();
    }

    public synchronized SalaryConfig getConfig() {
        return config;
    }

    public synchronized SalaryConfig updateConfig(SalaryConfig incoming) {
        if (incoming == null) {
            throw new IllegalArgumentException("配置内容不能为空");
        }
        // 在 ensureDefaults 初始化空集合之前先保留原有签到记录，避免前端漏传时误清空
        if (incoming.getCheckInRecords() == null && this.config != null && this.config.getCheckInRecords() != null) {
            incoming.setCheckInRecords(new HashMap<>(this.config.getCheckInRecords()));
        }
        ensureDefaults(incoming);
        this.config = incoming;
        save();
        return this.config;
    }

    public synchronized SalaryConfig resetDefault() {
        config = createDefaultConfig();
        save();
        return config;
    }

    public synchronized Map<String, Object> toggleCheckInDate(String dateKey) {
        LocalDate target = LocalDate.parse(dateKey, DATE_FMT);
        Map<String, Object> result = new LinkedHashMap<>();
        if (!isWorkDay(target, config)) {
            result.put("success", false);
            result.put("message", "休息日无法签到");
            result.put("config", config);
            return result;
        }
        CheckInRecord existing = config.getCheckInRecords().get(dateKey);
        if (existing != null && existing.isCheckedIn()) {
            config.getCheckInRecords().remove(dateKey);
            save();
            result.put("success", true);
            result.put("checkedIn", false);
            result.put("config", config);
            return result;
        }
        double bonus = config.getCheckInBonus() > 0 ? config.getCheckInBonus() : 20.0;
        CheckInRecord rec = new CheckInRecord(true, bonus, dateKey + " 09:00:00");
        config.getCheckInRecords().put(dateKey, rec);
        save();
        result.put("success", true);
        result.put("checkedIn", true);
        result.put("config", config);
        return result;
    }

    public synchronized SalaryConfig backfillMonthCheckIns() {
        ZonedDateTime nowBj = ZonedDateTime.now(BEIJING_ZONE);
        LocalDate today = nowBj.toLocalDate();
        LocalDate first = today.withDayOfMonth(1);
        double bonus = config.getCheckInBonus() > 0 ? config.getCheckInBonus() : 20.0;
        for (LocalDate d = first; d.isBefore(today); d = d.plusDays(1)) {
            if (isWorkDay(d, config)) {
                String k = d.format(DATE_FMT);
                if (!config.getCheckInRecords().containsKey(k)) {
                    config.getCheckInRecords().put(k, new CheckInRecord(true, bonus, k + " 09:00:00"));
                }
            }
        }
        save();
        return config;
    }

    public synchronized Map<String, Object> checkInToday() {
        ZonedDateTime nowBj = ZonedDateTime.now(BEIJING_ZONE);
        LocalDate today = nowBj.toLocalDate();
        String dateKey = today.format(DATE_FMT);
        double bonus = config.getCheckInBonus() > 0 ? config.getCheckInBonus() : 20.0;
        int bonusInt = (int) Math.round(bonus);

        Map<String, Object> result = new LinkedHashMap<>();
        if (!isWorkDay(today, config)) {
            result.put("success", false);
            result.put("message", "今天是休息日，仅工作日可签到领取 +" + bonusInt + " 元奖励");
            result.put("config", config);
            return result;
        }

        CheckInRecord existing = config.getCheckInRecords().get(dateKey);
        if (existing != null && existing.isCheckedIn()) {
            result.put("success", true);
            result.put("alreadyCheckedIn", true);
            result.put("message", "今天已经签到过啦，+" + bonusInt + " 元已计入今日日薪");
            result.put("record", existing);
            result.put("config", config);
            return result;
        }

        CheckInRecord record = new CheckInRecord(true, bonus, nowBj.format(TIME_FMT));
        config.getCheckInRecords().put(dateKey, record);
        save();

        result.put("success", true);
        result.put("alreadyCheckedIn", false);
        result.put("message", "工作日签到成功！今日日薪已直接 +" + bonusInt + " 元");
        result.put("record", record);
        result.put("config", config);
        return result;
    }

    public synchronized Map<String, Object> getStatePayload() {
        ZonedDateTime nowBj = ZonedDateTime.now(BEIJING_ZONE);
        LocalDate today = nowBj.toLocalDate();
        String dateKey = today.format(DATE_FMT);

        boolean todayIsWorkDay = isWorkDay(today, config);
        CheckInRecord todayCheckIn = config.getCheckInRecords().get(dateKey);
        boolean checkedInToday = todayCheckIn != null && todayCheckIn.isCheckedIn();

        Map<String, Object> payload = new LinkedHashMap<>();
        payload.put("config", config);
        payload.put("serverBeijingEpochMs", nowBj.toInstant().toEpochMilli());
        payload.put("todayDateKey", dateKey);
        payload.put("todayIsWorkDay", todayIsWorkDay);
        payload.put("checkedInToday", checkedInToday);
        payload.put("todayCheckInRecord", todayCheckIn);
        payload.put("storagePath", getNormalizedStoragePath());
        payload.put("lastSavedAt", lastSavedAt);
        return payload;
    }

    private String getNormalizedStoragePath() {
        try {
            return storageFile.toPath().toAbsolutePath().normalize().toString();
        } catch (Exception e) {
            return storageFile.getAbsolutePath().replace("\\\\", "\\");
        }
    }

    public boolean isWorkDay(LocalDate date, SalaryConfig cfg) {
        String key = date.format(DATE_FMT);
        String override = cfg.getDayOverrides().get(key);
        if ("off".equals(override)) return false;
        if ("work".equals(override) || "ot_15".equals(override) || "ot_20".equals(override) || "paid_leave".equals(override)) {
            return true;
        }
        if (cfg.isHolidayAutoEnabled()) {
            if (cnHolidays.contains(key)) return false;
            if (cnMakeups.contains(key)) return true;
        }

        int wd = date.getDayOfWeek().getValue() % 7; // 周日=0, 周一=1 ... 周六=6
        List<TimeSlot> slots = cfg.getSchedules().getOrDefault(wd, Collections.emptyList());
        boolean hasValidSlot = hasValidSlot(slots);

        if (wd == 6 && !isBigWeek(date, cfg)) {
            return false;
        }

        return hasValidSlot;
    }

    private boolean isBigWeek(LocalDate date, SalaryConfig cfg) {
        if ("every_sat".equals(cfg.getBigSmallMode())) return true;
        if ("disabled".equals(cfg.getBigSmallMode())) return false;
        LocalDate anchor = LocalDate.parse(cfg.getBigWeekAnchorMonday(), DATE_FMT);
        LocalDate monday = date.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        long weeks = Math.abs(ChronoUnit.WEEKS.between(anchor, monday));
        return weeks % 2 == 0;
    }

    private boolean hasValidSlot(List<TimeSlot> slots) {
        if (slots == null) return false;
        for (TimeSlot s : slots) {
            try {
                LocalTime st = LocalTime.parse(s.getStart());
                LocalTime en = LocalTime.parse(s.getEnd());
                if (en.isAfter(st)) return true;
            } catch (Exception e) {
                log.debug("忽略非法时间段格式: {} - {}", s.getStart(), s.getEnd());
            }
        }
        return false;
    }

    public SalaryConfig createDefaultConfig() {
        SalaryConfig c = new SalaryConfig();
        LocalDate today = LocalDate.now(BEIJING_ZONE);
        LocalDate thisMonday = today.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        c.setBigWeekAnchorMonday(thisMonday.format(DATE_FMT));
        c.setPayMode("daily");
        c.setDailyWage(170.0);
        c.setDailyCalcRule("daily_fixed");
        c.setMonthlySalary(5500.0);
        c.setMonthlyCalcRule("actual_workdays");
        c.setCustomMonthDays(22.0);
        c.setBigSmallMode("enabled");
        c.setMonthAdjustment(0.0);
        c.setCheckInBonus(20.0);

        Map<Integer, List<TimeSlot>> map = new HashMap<>();
        List<TimeSlot> nineHours = Arrays.asList(
                new TimeSlot("09:00", "11:50"),
                new TimeSlot("13:20", "18:00"),
                new TimeSlot("19:00", "20:30")
        );
        List<TimeSlot> sevenHalfHours = Arrays.asList(
                new TimeSlot("09:00", "11:50"),
                new TimeSlot("13:20", "18:00")
        );
        List<TimeSlot> satSevenHours = Arrays.asList(
                new TimeSlot("09:30", "11:50"),
                new TimeSlot("13:20", "18:00")
        );

        map.put(1, SalaryConfig.copySlots(nineHours));
        map.put(2, SalaryConfig.copySlots(sevenHalfHours));
        map.put(3, SalaryConfig.copySlots(nineHours));
        map.put(4, SalaryConfig.copySlots(nineHours));
        map.put(5, SalaryConfig.copySlots(sevenHalfHours));
        map.put(6, SalaryConfig.copySlots(satSevenHours));
        map.put(0, new ArrayList<>());
        c.setSchedules(map);

        c.setBudgetConfig(createDefaultBudgetConfig());
        c.setSavingsPlans(createDefaultSavingsPlans());
        c.setMonthlyLedgers(new ArrayList<>());
        c.setCustomWallpaperUrls(new ArrayList<>());
        c.setSoundEnabled(true);
        c.setDialLayout(new SalaryConfig.DialLayout());
        c.setPrivacyMode(false);
        c.setEcoMode(false);
        c.setHolidayAutoEnabled(true);
        c.setOffWorkSummaryEnabled(true);
        c.setHydrateReminderMin(60);
        c.setPaydayDay(15);
        c.setExtraTransactions(new ArrayList<>());

        LocalDate firstDay = today.withDayOfMonth(1);
        for (LocalDate d = firstDay; d.isBefore(today); d = d.plusDays(1)) {
            if (isWorkDay(d, c)) {
                String key = d.format(DATE_FMT);
                c.getCheckInRecords().put(key, new CheckInRecord(true, c.getCheckInBonus(), key + " 09:00:00"));
            }
        }
        return c;
    }

    private void ensureDefaults(SalaryConfig cfg) {
        if (cfg.getBigWeekAnchorMonday() == null || cfg.getBigWeekAnchorMonday().isBlank()) {
            LocalDate today = LocalDate.now(BEIJING_ZONE);
            cfg.setBigWeekAnchorMonday(today.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY)).format(DATE_FMT));
        }
        if (cfg.getSchedules() == null) cfg.setSchedules(new HashMap<>());
        if (cfg.getDayOverrides() == null) cfg.setDayOverrides(new HashMap<>());
        if (cfg.getCheckInRecords() == null) cfg.setCheckInRecords(new HashMap<>());
        if (cfg.getSkinConfig() == null) cfg.setSkinConfig(new SalaryConfig.SkinConfig());
        if (cfg.getCustomDailyIncentives() == null) cfg.setCustomDailyIncentives(new ArrayList<>());
        if (cfg.getCustomMonthlyIncentives() == null) cfg.setCustomMonthlyIncentives(new ArrayList<>());
        if (cfg.getWeatherCity() == null || cfg.getWeatherCity().isBlank()) {
            cfg.setWeatherCity("北京");
            cfg.setWeatherLat(39.9042);
            cfg.setWeatherLon(116.4074);
        }
        if (cfg.getBudgetConfig() == null) cfg.setBudgetConfig(createDefaultBudgetConfig());
        if (cfg.getBudgetConfig().getExpenses() == null) cfg.getBudgetConfig().setExpenses(createDefaultBudgetConfig().getExpenses());
        if (cfg.getMonthlyLedgers() == null) cfg.setMonthlyLedgers(new ArrayList<>());
        if (cfg.getSavingsPlans() == null) cfg.setSavingsPlans(createDefaultSavingsPlans());
        if (cfg.getCustomWallpaperUrls() == null) cfg.setCustomWallpaperUrls(new ArrayList<>());
        if (cfg.getExtraTransactions() == null) cfg.setExtraTransactions(new ArrayList<>());
        if (cfg.getHydrateReminderMin() < 0) cfg.setHydrateReminderMin(60);
        if (cfg.getPaydayDay() < 1 || cfg.getPaydayDay() > 31) cfg.setPaydayDay(15);
        if (cfg.getSkinConfig().getSelectedWallpaperIndex() < 0) cfg.getSkinConfig().setSelectedWallpaperIndex(0);
        if (cfg.getSkinConfig().getFavoriteWallpapers() == null) cfg.getSkinConfig().setFavoriteWallpapers(new ArrayList<>());
        if (cfg.getSkinConfig().getCarouselIntervalSec() <= 10) cfg.getSkinConfig().setCarouselIntervalSec(60);
        normalizeOpacitySettings(cfg.getSkinConfig());
        if (cfg.getDialLayout() == null) cfg.setDialLayout(new SalaryConfig.DialLayout());
        if (cfg.getDialLayout().getPresetMode() == null || cfg.getDialLayout().getPresetMode().isBlank()) {
            cfg.getDialLayout().setPresetMode("classic");
        }
        if (cfg.getDialLayout().getSalaryDial() == null) cfg.getDialLayout().setSalaryDial(new SalaryConfig.DialRect(4.0, 14.0, 1.0));
        if (cfg.getDialLayout().getOffWorkDial() == null) cfg.getDialLayout().setOffWorkDial(new SalaryConfig.DialRect(66.0, 14.0, 1.0));
        if (cfg.getCheckInBonus() <= 0) cfg.setCheckInBonus(20.0);
    }

    private void normalizeOpacitySettings(SalaryConfig.SkinConfig skin) {
        skin.setCardOpacity(clampDouble(skin.getCardOpacity(), 0.0, 1.0, 0.44));
        skin.setBgOverlayOpacity(clampDouble(skin.getBgOverlayOpacity(), 0.0, 0.6, 0.0));
        skin.setComponentOpacity(clampDouble(skin.getComponentOpacity(), 0.15, 1.0, 1.0));
        int blur = skin.getGlassBlur() == null ? 14 : skin.getGlassBlur();
        skin.setGlassBlur(Math.max(0, Math.min(24, blur)));
        skin.setNavOpacity(clampNullableDouble(skin.getNavOpacity(), 0.15, 1.0));
        skin.setDialOpacity(clampNullableDouble(skin.getDialOpacity(), 0.15, 1.0));
        skin.setMotivationOpacity(clampNullableDouble(skin.getMotivationOpacity(), 0.15, 1.0));
    }

    private double clampDouble(Double val, double min, double max, double fallback) {
        if (val == null || Double.isNaN(val) || Double.isInfinite(val)) return fallback;
        return Math.max(min, Math.min(max, val));
    }

    private Double clampNullableDouble(Double val, double min, double max) {
        if (val == null || Double.isNaN(val) || Double.isInfinite(val)) return null;
        return Math.max(min, Math.min(max, val));
    }

    private SalaryConfig.BudgetConfig createDefaultBudgetConfig() {
        SalaryConfig.BudgetConfig b = new SalaryConfig.BudgetConfig();
        b.setUseLiveIncome(true);
        b.setManualMonthlyIncome(7000.0);
        b.setTargetMonthlySaving(2500.0);
        b.setExpenses(new ArrayList<>(Arrays.asList(
                new SalaryConfig.ExpenseItem("exp_rent", "房租住宿", "🏠", 2000.0, "#38bdf8"),
                new SalaryConfig.ExpenseItem("exp_traffic", "交通出行", "🚇", 500.0, "#a78bfa"),
                new SalaryConfig.ExpenseItem("exp_life", "日常餐饮生活费", "🍜", 2000.0, "#fb923c"),
                new SalaryConfig.ExpenseItem("exp_other", "休闲购物备用", "🛍️", 0.0, "#f472b6")
        )));
        return b;
    }

    private List<SalaryConfig.SavingsPlan> createDefaultSavingsPlans() {
        return new ArrayList<>(Arrays.asList(
                new SalaryConfig.SavingsPlan("plan_eu", "攒够 1w 去欧洲旅游", "✈️", 10000.0, 2500.0, false),
                new SalaryConfig.SavingsPlan("plan_eye", "做近视激光手术摘掉眼镜", "👓", 15000.0, 1500.0, false),
                new SalaryConfig.SavingsPlan("plan_trip", "国内治愈海边短途旅游", "🚄", 2000.0, 800.0, false)
        ));
    }

    private void save() {
        try {
            File parent = storageFile.getParentFile();
            if (parent != null && !parent.exists()) {
                parent.mkdirs();
            }

            Path targetPath = storageFile.toPath();
            Path tmpPath = new File(storageFile.getAbsolutePath() + ".tmp").toPath();

            // 1. 写入临时文件，避免写入半截损坏主数据
            objectMapper.writeValue(tmpPath.toFile(), config);

            // 2. 已有有效主文件时保留一份上一版本 .bak 备份
            if (Files.exists(targetPath) && Files.size(targetPath) > 0) {
                Files.copy(targetPath, backupFile.toPath(), StandardCopyOption.REPLACE_EXISTING);
            }

            // 3. 原子替换主文件
            try {
                Files.move(tmpPath, targetPath, StandardCopyOption.REPLACE_EXISTING, StandardCopyOption.ATOMIC_MOVE);
            } catch (AtomicMoveNotSupportedException ignored) {
                Files.move(tmpPath, targetPath, StandardCopyOption.REPLACE_EXISTING);
            }

            lastSavedAt = ZonedDateTime.now(BEIJING_ZONE).format(TIME_FMT);
        } catch (IOException e) {
            throw new RuntimeException("保存配置失败: " + e.getMessage(), e);
        }
    }
}
