package com.salary.tracker.service;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.SerializationFeature;
import com.salary.tracker.model.SalaryConfig;
import com.salary.tracker.model.SalaryConfig.CheckInRecord;
import com.salary.tracker.model.SalaryConfig.TimeSlot;
import jakarta.annotation.PostConstruct;
import org.springframework.stereotype.Service;

import java.io.File;
import java.io.IOException;
import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.time.temporal.ChronoUnit;
import java.time.temporal.TemporalAdjusters;
import java.util.*;

@Service
public class SalaryService {

    public static final ZoneId BEIJING_ZONE = ZoneId.of("Asia/Shanghai");
    private static final DateTimeFormatter DATE_FMT = DateTimeFormatter.ofPattern("yyyy-MM-dd");
    private static final DateTimeFormatter TIME_FMT = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
    private final ObjectMapper objectMapper = new ObjectMapper().enable(SerializationFeature.INDENT_OUTPUT);
    private final File storageFile = new File("data/salary-config.json");

    private SalaryConfig config;

    @PostConstruct
    public synchronized void init() {
        if (storageFile.exists()) {
            try {
                config = objectMapper.readValue(storageFile, SalaryConfig.class);
                ensureDefaults(config);
                return;
            } catch (IOException ignored) {
            }
        }
        config = createDefaultConfig();
        save();
    }

    public synchronized SalaryConfig getConfig() {
        return config;
    }

    public synchronized SalaryConfig updateConfig(SalaryConfig incoming) {
        ensureDefaults(incoming);
        // 保留服务端记录的签到数据，避免前端旧状态误覆盖（除非明确传了）
        if (incoming.getCheckInRecords() == null || incoming.getCheckInRecords().isEmpty()) {
            incoming.setCheckInRecords(config.getCheckInRecords());
        }
        this.config = incoming;
        save();
        return this.config;
    }

    public synchronized SalaryConfig resetDefault() {
        Map<String, CheckInRecord> preservedCheckIns = config != null ? config.getCheckInRecords() : new HashMap<>();
        config = createDefaultConfig();
        config.setCheckInRecords(preservedCheckIns);
        save();
        return config;
    }

    public synchronized Map<String, Object> checkInToday() {
        ZonedDateTime nowBj = ZonedDateTime.now(BEIJING_ZONE);
        LocalDate today = nowBj.toLocalDate();
        String dateKey = today.format(DATE_FMT);

        Map<String, Object> result = new LinkedHashMap<>();
        if (!isWorkDay(today, config)) {
            result.put("success", false);
            result.put("message", "今天是休息日，仅工作日可签到领取 +20 元奖励");
            result.put("config", config);
            return result;
        }

        CheckInRecord existing = config.getCheckInRecords().get(dateKey);
        if (existing != null && existing.isCheckedIn()) {
            result.put("success", true);
            result.put("alreadyCheckedIn", true);
            result.put("message", "今天已经签到过啦，+20 元已计入今日日薪");
            result.put("record", existing);
            result.put("config", config);
            return result;
        }

        double bonus = config.getCheckInBonus() > 0 ? config.getCheckInBonus() : 20.0;
        CheckInRecord record = new CheckInRecord(true, bonus, nowBj.format(TIME_FMT));
        config.getCheckInRecords().put(dateKey, record);
        save();

        result.put("success", true);
        result.put("alreadyCheckedIn", false);
        result.put("message", "工作日签到成功！今日日薪已直接 +" + (int) bonus + " 元");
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
        return payload;
    }

    public boolean isWorkDay(LocalDate date, SalaryConfig cfg) {
        String key = date.format(DATE_FMT);
        String override = cfg.getDayOverrides().get(key);
        if ("off".equals(override)) return false;

        int wd = date.getDayOfWeek().getValue() % 7; // 周日=0, 周一=1 ... 周六=6
        List<TimeSlot> slots = cfg.getSchedules().getOrDefault(wd, Collections.emptyList());
        boolean hasValidSlot = hasValidSlot(slots);

        if (wd == 6 && !"work".equals(override)) {
            if (!isBigWeek(date, cfg)) {
                return false;
            }
        }

        if ("work".equals(override)) {
            return true;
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
            } catch (Exception ignored) {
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
        if (cfg.getCheckInBonus() <= 0) cfg.setCheckInBonus(20.0);
    }

    private void save() {
        try {
            if (storageFile.getParentFile() != null && !storageFile.getParentFile().exists()) {
                storageFile.getParentFile().mkdirs();
            }
            objectMapper.writeValue(storageFile, config);
        } catch (IOException e) {
            throw new RuntimeException("保存配置失败: " + e.getMessage(), e);
        }
    }
}
