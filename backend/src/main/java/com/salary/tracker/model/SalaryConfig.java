package com.salary.tracker.model;

import com.fasterxml.jackson.annotation.JsonIgnoreProperties;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

@JsonIgnoreProperties(ignoreUnknown = true)
public class SalaryConfig {

    public static class TimeSlot {
        private String start;
        private String end;

        public TimeSlot() {}

        public TimeSlot(String start, String end) {
            this.start = start;
            this.end = end;
        }

        public String getStart() { return start; }
        public void setStart(String start) { this.start = start; }
        public String getEnd() { return end; }
        public void setEnd(String end) { this.end = end; }
    }

    public static class CheckInRecord {
        private boolean checkedIn;
        private double bonusAmount;
        private String checkInTime;

        public CheckInRecord() {}

        public CheckInRecord(boolean checkedIn, double bonusAmount, String checkInTime) {
            this.checkedIn = checkedIn;
            this.bonusAmount = bonusAmount;
            this.checkInTime = checkInTime;
        }

        public boolean isCheckedIn() { return checkedIn; }
        public void setCheckedIn(boolean checkedIn) { this.checkedIn = checkedIn; }
        public double getBonusAmount() { return bonusAmount; }
        public void setBonusAmount(double bonusAmount) { this.bonusAmount = bonusAmount; }
        public String getCheckInTime() { return checkInTime; }
        public void setCheckInTime(String checkInTime) { this.checkInTime = checkInTime; }
    }

    public static class ExpenseItem {
        private String id;
        private String name;
        private String icon;
        private double amount;
        private String color;

        public ExpenseItem() {}

        public ExpenseItem(String id, String name, String icon, double amount, String color) {
            this.id = id;
            this.name = name;
            this.icon = icon;
            this.amount = amount;
            this.color = color;
        }

        public String getId() { return id; }
        public void setId(String id) { this.id = id; }
        public String getName() { return name; }
        public void setName(String name) { this.name = name; }
        public String getIcon() { return icon; }
        public void setIcon(String icon) { this.icon = icon; }
        public double getAmount() { return amount; }
        public void setAmount(double amount) { this.amount = amount; }
        public String getColor() { return color; }
        public void setColor(String color) { this.color = color; }
    }

    public static class BudgetConfig {
        private boolean useLiveIncome = true;
        private double manualMonthlyIncome = 7000.0;
        private double targetMonthlySaving = 2500.0;
        private List<ExpenseItem> expenses = new ArrayList<>();

        public boolean isUseLiveIncome() { return useLiveIncome; }
        public void setUseLiveIncome(boolean useLiveIncome) { this.useLiveIncome = useLiveIncome; }
        public double getManualMonthlyIncome() { return manualMonthlyIncome; }
        public void setManualMonthlyIncome(double manualMonthlyIncome) { this.manualMonthlyIncome = manualMonthlyIncome; }
        public double getTargetMonthlySaving() { return targetMonthlySaving; }
        public void setTargetMonthlySaving(double targetMonthlySaving) { this.targetMonthlySaving = targetMonthlySaving; }
        public List<ExpenseItem> getExpenses() { return expenses; }
        public void setExpenses(List<ExpenseItem> expenses) { this.expenses = expenses; }
    }

    public static class MonthlyLedger {
        private String monthKey;
        private double income;
        private double totalExpense;
        private double actualSaved;
        private double targetSaved;
        private boolean achieved;
        private String note;

        public MonthlyLedger() {}

        public MonthlyLedger(String monthKey, double income, double totalExpense, double actualSaved, double targetSaved, boolean achieved, String note) {
            this.monthKey = monthKey;
            this.income = income;
            this.totalExpense = totalExpense;
            this.actualSaved = actualSaved;
            this.targetSaved = targetSaved;
            this.achieved = achieved;
            this.note = note;
        }

        public String getMonthKey() { return monthKey; }
        public void setMonthKey(String monthKey) { this.monthKey = monthKey; }
        public double getIncome() { return income; }
        public void setIncome(double income) { this.income = income; }
        public double getTotalExpense() { return totalExpense; }
        public void setTotalExpense(double totalExpense) { this.totalExpense = totalExpense; }
        public double getActualSaved() { return actualSaved; }
        public void setActualSaved(double actualSaved) { this.actualSaved = actualSaved; }
        public double getTargetSaved() { return targetSaved; }
        public void setTargetSaved(double targetSaved) { this.targetSaved = targetSaved; }
        public boolean isAchieved() { return achieved; }
        public void setAchieved(boolean achieved) { this.achieved = achieved; }
        public String getNote() { return note; }
        public void setNote(String note) { this.note = note; }
    }

    public static class SavingsPlan {
        private String id;
        private String name;
        private String icon;
        private double targetAmount;
        private double savedAmount;
        private boolean celebrated;

        public SavingsPlan() {}

        public SavingsPlan(String id, String name, String icon, double targetAmount, double savedAmount, boolean celebrated) {
            this.id = id;
            this.name = name;
            this.icon = icon;
            this.targetAmount = targetAmount;
            this.savedAmount = savedAmount;
            this.celebrated = celebrated;
        }

        public String getId() { return id; }
        public void setId(String id) { this.id = id; }
        public String getName() { return name; }
        public void setName(String name) { this.name = name; }
        public String getIcon() { return icon; }
        public void setIcon(String icon) { this.icon = icon; }
        public double getTargetAmount() { return targetAmount; }
        public void setTargetAmount(double targetAmount) { this.targetAmount = targetAmount; }
        public double getSavedAmount() { return savedAmount; }
        public void setSavedAmount(double savedAmount) { this.savedAmount = savedAmount; }
        public boolean isCelebrated() { return celebrated; }
        public void setCelebrated(boolean celebrated) { this.celebrated = celebrated; }
    }

    public static class DialRect {
        private double leftPct;
        private double topPct;
        private double scale = 1.0;

        public DialRect() {}

        public DialRect(double leftPct, double topPct, double scale) {
            this.leftPct = leftPct;
            this.topPct = topPct;
            this.scale = scale;
        }

        public double getLeftPct() { return leftPct; }
        public void setLeftPct(double leftPct) { this.leftPct = leftPct; }
        public double getTopPct() { return topPct; }
        public void setTopPct(double topPct) { this.topPct = topPct; }
        public double getScale() { return scale; }
        public void setScale(double scale) { this.scale = scale; }
    }

    @JsonIgnoreProperties(ignoreUnknown = true)
    public static class DialLayout {
        private boolean customPositioned = false;
        private String presetMode = "classic";
        private DialRect salaryDial = new DialRect(4.0, 14.0, 1.0);
        private DialRect offWorkDial = new DialRect(66.0, 14.0, 1.0);

        public boolean isCustomPositioned() { return customPositioned; }
        public void setCustomPositioned(boolean customPositioned) { this.customPositioned = customPositioned; }
        public String getPresetMode() { return presetMode; }
        public void setPresetMode(String presetMode) { this.presetMode = presetMode; }
        public DialRect getSalaryDial() { return salaryDial; }
        public void setSalaryDial(DialRect salaryDial) { this.salaryDial = salaryDial; }
        public DialRect getOffWorkDial() { return offWorkDial; }
        public void setOffWorkDial(DialRect offWorkDial) { this.offWorkDial = offWorkDial; }
    }

    public static class CustomWallpaperItem {
        private String id;
        private String name;
        private String url;

        public CustomWallpaperItem() {}

        public CustomWallpaperItem(String id, String name, String url) {
            this.id = id;
            this.name = name;
            this.url = url;
        }

        public String getId() { return id; }
        public void setId(String id) { this.id = id; }
        public String getName() { return name; }
        public void setName(String name) { this.name = name; }
        public String getUrl() { return url; }
        public void setUrl(String url) { this.url = url; }
    }

    @JsonIgnoreProperties(ignoreUnknown = true)
    public static class ExtraTransaction {
        private String id;
        private String dateKey;
        private String monthKey;
        private String type = "expense";
        private String icon = "☕";
        private String note = "";
        private double amount;

        public ExtraTransaction() {}

        public ExtraTransaction(String id, String dateKey, String monthKey, String type, String icon, String note, double amount) {
            this.id = id;
            this.dateKey = dateKey;
            this.monthKey = monthKey;
            this.type = type;
            this.icon = icon;
            this.note = note;
            this.amount = amount;
        }

        public String getId() { return id; }
        public void setId(String id) { this.id = id; }
        public String getDateKey() { return dateKey; }
        public void setDateKey(String dateKey) { this.dateKey = dateKey; }
        public String getMonthKey() { return monthKey; }
        public void setMonthKey(String monthKey) { this.monthKey = monthKey; }
        public String getType() { return type; }
        public void setType(String type) { this.type = type; }
        public String getIcon() { return icon; }
        public void setIcon(String icon) { this.icon = icon; }
        public String getNote() { return note; }
        public void setNote(String note) { this.note = note; }
        public double getAmount() { return amount; }
        public void setAmount(double amount) { this.amount = amount; }
    }

    public static class IncentiveItem {
        private double amount;
        private String icon;
        private String text;

        public IncentiveItem() {}

        public IncentiveItem(double amount, String icon, String text) {
            this.amount = amount;
            this.icon = icon;
            this.text = text;
        }

        public double getAmount() { return amount; }
        public void setAmount(double amount) { this.amount = amount; }
        public String getIcon() { return icon; }
        public void setIcon(String icon) { this.icon = icon; }
        public String getText() { return text; }
        public void setText(String text) { this.text = text; }
    }

    @JsonIgnoreProperties(ignoreUnknown = true)
    public static class SkinConfig {
        private String skinId = "maltese";
        private String styleId = "tech";
        private boolean carouselEnabled = true;
        private int carouselIntervalSec = 60;
        private double cardOpacity = 0.44;
        private double bgOverlayOpacity = 0.0;
        private Double componentOpacity = 1.0;
        private Integer glassBlur = 14;
        private Double navOpacity = null;
        private Double dialOpacity = null;
        private Double motivationOpacity = null;
        private int selectedWallpaperIndex = 0;
        private List<String> favoriteWallpapers = new ArrayList<>();

        public String getSkinId() { return skinId; }
        public void setSkinId(String skinId) { this.skinId = skinId; }
        public String getStyleId() { return styleId; }
        public void setStyleId(String styleId) { this.styleId = styleId; }
        public boolean isCarouselEnabled() { return carouselEnabled; }
        public void setCarouselEnabled(boolean carouselEnabled) { this.carouselEnabled = carouselEnabled; }
        public int getCarouselIntervalSec() { return carouselIntervalSec; }
        public void setCarouselIntervalSec(int carouselIntervalSec) { this.carouselIntervalSec = carouselIntervalSec; }
        public double getCardOpacity() { return cardOpacity; }
        public void setCardOpacity(double cardOpacity) { this.cardOpacity = cardOpacity; }
        public double getBgOverlayOpacity() { return bgOverlayOpacity; }
        public void setBgOverlayOpacity(double bgOverlayOpacity) { this.bgOverlayOpacity = bgOverlayOpacity; }
        public Double getComponentOpacity() { return componentOpacity; }
        public void setComponentOpacity(Double componentOpacity) { this.componentOpacity = componentOpacity; }
        public Integer getGlassBlur() { return glassBlur; }
        public void setGlassBlur(Integer glassBlur) { this.glassBlur = glassBlur; }
        public Double getNavOpacity() { return navOpacity; }
        public void setNavOpacity(Double navOpacity) { this.navOpacity = navOpacity; }
        public Double getDialOpacity() { return dialOpacity; }
        public void setDialOpacity(Double dialOpacity) { this.dialOpacity = dialOpacity; }
        public Double getMotivationOpacity() { return motivationOpacity; }
        public void setMotivationOpacity(Double motivationOpacity) { this.motivationOpacity = motivationOpacity; }
        public int getSelectedWallpaperIndex() { return selectedWallpaperIndex; }
        public void setSelectedWallpaperIndex(int selectedWallpaperIndex) { this.selectedWallpaperIndex = selectedWallpaperIndex; }
        public List<String> getFavoriteWallpapers() { return favoriteWallpapers; }
        public void setFavoriteWallpapers(List<String> favoriteWallpapers) { this.favoriteWallpapers = favoriteWallpapers; }
    }

    // "daily" | "monthly"
    private String payMode = "daily";
    // 日薪模式配置
    private double dailyWage = 170.0;
    // "daily_fixed" | "hourly_rate"
    private String dailyCalcRule = "daily_fixed";

    // 月薪模式配置
    private double monthlySalary = 5500.0;
    // "actual_workdays" | "legal_2175" | "custom_days"
    private String monthlyCalcRule = "actual_workdays";
    private double customMonthDays = 22.0;

    // 大小周配置: "enabled" | "every_sat" | "disabled"
    private String bigSmallMode = "enabled";
    private String bigWeekAnchorMonday;

    // 本月额外补贴/扣款
    private double monthAdjustment = 0.0;

    // 餐补与实习补贴
    private String mealAllowanceMode = "daily"; // "daily" | "monthly"
    private double mealAllowanceAmount = 0.0;
    private String internSubsidyMode = "monthly"; // "monthly" | "daily"
    private double internSubsidyAmount = 0.0;

    // 每日签到奖励金额（默认 20 元）
    private double checkInBonus = 20.0;

    // 星期 -> 工作时段 (0=周日, 1=周一 ... 6=周六)
    private Map<Integer, List<TimeSlot>> schedules = new HashMap<>();

    // 指定日期覆盖: "YYYY-MM-DD" -> "work" | "off"
    private Map<String, String> dayOverrides = new HashMap<>();

    // 签到记录: "YYYY-MM-DD" -> CheckInRecord
    private Map<String, CheckInRecord> checkInRecords = new HashMap<>();

    // 皮肤设置
    private SkinConfig skinConfig = new SkinConfig();

    // 天气城市配置
    private String weatherCity = "北京";
    private double weatherLat = 39.9042;
    private double weatherLon = 116.4074;

    // 自定义激励目标列表
    private List<IncentiveItem> customDailyIncentives = new ArrayList<>();
    private List<IncentiveItem> customMonthlyIncentives = new ArrayList<>();

    // 算账系统与攒钱计划配置
    private BudgetConfig budgetConfig = new BudgetConfig();
    private List<MonthlyLedger> monthlyLedgers = new ArrayList<>();
    private List<SavingsPlan> savingsPlans = new ArrayList<>();
    private List<CustomWallpaperItem> customWallpaperUrls = new ArrayList<>();
    private boolean soundEnabled = true;
    private DialLayout dialLayout = new DialLayout();
    private boolean privacyMode = false;
    private boolean ecoMode = false;
    private boolean holidayAutoEnabled = true;
    private boolean offWorkSummaryEnabled = true;
    private int hydrateReminderMin = 60;
    private int paydayDay = 15;
    private boolean motivationCollapsed = false;
    private List<ExtraTransaction> extraTransactions = new ArrayList<>();

    public String getPayMode() { return payMode; }
    public void setPayMode(String payMode) { this.payMode = payMode; }
    public double getDailyWage() { return dailyWage; }
    public void setDailyWage(double dailyWage) { this.dailyWage = dailyWage; }
    public String getDailyCalcRule() { return dailyCalcRule; }
    public void setDailyCalcRule(String dailyCalcRule) { this.dailyCalcRule = dailyCalcRule; }
    public double getMonthlySalary() { return monthlySalary; }
    public void setMonthlySalary(double monthlySalary) { this.monthlySalary = monthlySalary; }
    public String getMonthlyCalcRule() { return monthlyCalcRule; }
    public void setMonthlyCalcRule(String monthlyCalcRule) { this.monthlyCalcRule = monthlyCalcRule; }
    public double getCustomMonthDays() { return customMonthDays; }
    public void setCustomMonthDays(double customMonthDays) { this.customMonthDays = customMonthDays; }
    public String getBigSmallMode() { return bigSmallMode; }
    public void setBigSmallMode(String bigSmallMode) { this.bigSmallMode = bigSmallMode; }
    public String getBigWeekAnchorMonday() { return bigWeekAnchorMonday; }
    public void setBigWeekAnchorMonday(String bigWeekAnchorMonday) { this.bigWeekAnchorMonday = bigWeekAnchorMonday; }
    public double getMonthAdjustment() { return monthAdjustment; }
    public void setMonthAdjustment(double monthAdjustment) { this.monthAdjustment = monthAdjustment; }
    public String getMealAllowanceMode() { return mealAllowanceMode; }
    public void setMealAllowanceMode(String mealAllowanceMode) { this.mealAllowanceMode = mealAllowanceMode; }
    public double getMealAllowanceAmount() { return mealAllowanceAmount; }
    public void setMealAllowanceAmount(double mealAllowanceAmount) { this.mealAllowanceAmount = mealAllowanceAmount; }
    public String getInternSubsidyMode() { return internSubsidyMode; }
    public void setInternSubsidyMode(String internSubsidyMode) { this.internSubsidyMode = internSubsidyMode; }
    public double getInternSubsidyAmount() { return internSubsidyAmount; }
    public void setInternSubsidyAmount(double internSubsidyAmount) { this.internSubsidyAmount = internSubsidyAmount; }
    public double getCheckInBonus() { return checkInBonus; }
    public void setCheckInBonus(double checkInBonus) { this.checkInBonus = checkInBonus; }
    public Map<Integer, List<TimeSlot>> getSchedules() { return schedules; }
    public void setSchedules(Map<Integer, List<TimeSlot>> schedules) { this.schedules = schedules; }
    public Map<String, String> getDayOverrides() { return dayOverrides; }
    public void setDayOverrides(Map<String, String> dayOverrides) { this.dayOverrides = dayOverrides; }
    public Map<String, CheckInRecord> getCheckInRecords() { return checkInRecords; }
    public void setCheckInRecords(Map<String, CheckInRecord> checkInRecords) { this.checkInRecords = checkInRecords; }
    public SkinConfig getSkinConfig() { return skinConfig; }
    public void setSkinConfig(SkinConfig skinConfig) { this.skinConfig = skinConfig; }
    public String getWeatherCity() { return weatherCity; }
    public void setWeatherCity(String weatherCity) { this.weatherCity = weatherCity; }
    public double getWeatherLat() { return weatherLat; }
    public void setWeatherLat(double weatherLat) { this.weatherLat = weatherLat; }
    public double getWeatherLon() { return weatherLon; }
    public void setWeatherLon(double weatherLon) { this.weatherLon = weatherLon; }
    public List<IncentiveItem> getCustomDailyIncentives() { return customDailyIncentives; }
    public void setCustomDailyIncentives(List<IncentiveItem> customDailyIncentives) { this.customDailyIncentives = customDailyIncentives; }
    public List<IncentiveItem> getCustomMonthlyIncentives() { return customMonthlyIncentives; }
    public void setCustomMonthlyIncentives(List<IncentiveItem> customMonthlyIncentives) { this.customMonthlyIncentives = customMonthlyIncentives; }
    public BudgetConfig getBudgetConfig() { return budgetConfig; }
    public void setBudgetConfig(BudgetConfig budgetConfig) { this.budgetConfig = budgetConfig; }
    public List<MonthlyLedger> getMonthlyLedgers() { return monthlyLedgers; }
    public void setMonthlyLedgers(List<MonthlyLedger> monthlyLedgers) { this.monthlyLedgers = monthlyLedgers; }
    public List<SavingsPlan> getSavingsPlans() { return savingsPlans; }
    public void setSavingsPlans(List<SavingsPlan> savingsPlans) { this.savingsPlans = savingsPlans; }
    public List<CustomWallpaperItem> getCustomWallpaperUrls() { return customWallpaperUrls; }
    public void setCustomWallpaperUrls(List<CustomWallpaperItem> customWallpaperUrls) { this.customWallpaperUrls = customWallpaperUrls; }
    public boolean isSoundEnabled() { return soundEnabled; }
    public void setSoundEnabled(boolean soundEnabled) { this.soundEnabled = soundEnabled; }
    public DialLayout getDialLayout() { return dialLayout; }
    public void setDialLayout(DialLayout dialLayout) { this.dialLayout = dialLayout; }
    public boolean isPrivacyMode() { return privacyMode; }
    public void setPrivacyMode(boolean privacyMode) { this.privacyMode = privacyMode; }
    public boolean isEcoMode() { return ecoMode; }
    public void setEcoMode(boolean ecoMode) { this.ecoMode = ecoMode; }
    public boolean isHolidayAutoEnabled() { return holidayAutoEnabled; }
    public void setHolidayAutoEnabled(boolean holidayAutoEnabled) { this.holidayAutoEnabled = holidayAutoEnabled; }
    public boolean isOffWorkSummaryEnabled() { return offWorkSummaryEnabled; }
    public void setOffWorkSummaryEnabled(boolean offWorkSummaryEnabled) { this.offWorkSummaryEnabled = offWorkSummaryEnabled; }
    public int getHydrateReminderMin() { return hydrateReminderMin; }
    public void setHydrateReminderMin(int hydrateReminderMin) { this.hydrateReminderMin = hydrateReminderMin; }
    public int getPaydayDay() { return paydayDay; }
    public void setPaydayDay(int paydayDay) { this.paydayDay = paydayDay; }
    public boolean isMotivationCollapsed() { return motivationCollapsed; }
    public void setMotivationCollapsed(boolean motivationCollapsed) { this.motivationCollapsed = motivationCollapsed; }
    public List<ExtraTransaction> getExtraTransactions() { return extraTransactions; }
    public void setExtraTransactions(List<ExtraTransaction> extraTransactions) { this.extraTransactions = extraTransactions; }

    public static List<TimeSlot> copySlots(List<TimeSlot> src) {
        List<TimeSlot> res = new ArrayList<>();
        if (src != null) {
            for (TimeSlot s : src) {
                res.add(new TimeSlot(s.getStart(), s.getEnd()));
            }
        }
        return res;
    }
}
