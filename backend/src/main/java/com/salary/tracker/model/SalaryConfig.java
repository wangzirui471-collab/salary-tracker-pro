package com.salary.tracker.model;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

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

    public static class SkinConfig {
        private String skinId = "maltese";
        private String styleId = "tech";
        private boolean carouselEnabled = true;
        private int carouselIntervalSec = 8;
        private double cardOpacity = 0.44;
        private double bgOverlayOpacity = 0.0;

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
