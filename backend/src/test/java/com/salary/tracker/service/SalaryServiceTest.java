package com.salary.tracker.service;

import com.salary.tracker.model.SalaryConfig;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.LocalDate;
import java.util.Arrays;
import java.util.List;
import java.util.Map;

import static org.junit.jupiter.api.Assertions.*;

class SalaryServiceTest {

    @TempDir
    Path tempDir;

    @Test
    void atomicSaveGeneratesBackupAndRecoversFromCorruptMainFile() throws Exception {
        File storageFile = tempDir.resolve("salary-config.json").toFile();
        File legacyFile = tempDir.resolve("legacy-config.json").toFile();

        SalaryService service = new SalaryService(storageFile, legacyFile);
        service.init();

        // 修改薪资与自定义字段并保存，触发生成 .bak 备份
        SalaryConfig updated = service.getConfig();
        updated.setDailyWage(320.0);
        updated.setWeatherCity("深圳");
        service.updateConfig(updated);

        SalaryConfig second = service.getConfig();
        second.setDailyWage(360.0);
        service.updateConfig(second);

        File bakFile = new File(storageFile.getAbsolutePath() + ".bak");
        assertTrue(bakFile.exists(), "更新保存后应生成 .bak 备份文件");

        // 故意损坏主配置文件
        Files.writeString(storageFile.toPath(), "{ bad json content !!!", StandardCharsets.UTF_8);

        SalaryService recovered = new SalaryService(storageFile, legacyFile);
        recovered.init();

        assertEquals(320.0, recovered.getConfig().getDailyWage(), 0.01, "主文件损坏后应从 .bak 自动恢复上一版本");
        assertEquals("深圳", recovered.getConfig().getWeatherCity());

        long corruptCount = Arrays.stream(tempDir.toFile().listFiles())
                .filter(f -> f.getName().contains(".corrupt-"))
                .count();
        assertTrue(corruptCount >= 1, "损坏的主配置文件应被隔离留底而不能静默删除");
    }

    @Test
    void updateConfigPreservesCheckInsWhenIncomingCheckInsIsNull() {
        File storageFile = tempDir.resolve("salary-config.json").toFile();
        File legacyFile = tempDir.resolve("legacy-config.json").toFile();

        SalaryService service = new SalaryService(storageFile, legacyFile);
        service.init();

        // 模拟存在已有打卡记录
        service.getConfig().getCheckInRecords().put("2026-12-01",
                new SalaryConfig.CheckInRecord(true, 35.0, "2026-12-01 09:00:00"));
        service.updateConfig(service.getConfig());

        // 模拟前端请求漏传 checkInRecords (null)
        SalaryConfig incomingWithoutCheckIns = new SalaryConfig();
        incomingWithoutCheckIns.setDailyWage(260.0);
        incomingWithoutCheckIns.setCheckInRecords(null);

        SalaryConfig saved = service.updateConfig(incomingWithoutCheckIns);
        assertTrue(saved.getCheckInRecords().containsKey("2026-12-01"),
                "传入 checkInRecords 为 null 时不应丢失历史签到记录");
        assertEquals(35.0, saved.getCheckInRecords().get("2026-12-01").getBonusAmount(), 0.01);
    }

    @Test
    void holidayMakeupAndBigSmallWeekRulesWorkCorrectly() {
        File storageFile = tempDir.resolve("salary-config.json").toFile();
        File legacyFile = tempDir.resolve("legacy-config.json").toFile();

        SalaryService service = new SalaryService(storageFile, legacyFile);
        service.init();

        SalaryConfig cfg = service.getConfig();
        cfg.setHolidayAutoEnabled(true);
        cfg.setBigSmallMode("enabled");
        // 将某周设为大周锚点（2026-03-02 是周一，该周周六 2026-03-07 应为大周上班，隔周 2026-03-14 应为小周休息）
        cfg.setBigWeekAnchorMonday("2026-03-02");

        // 共享清单中的 2026 & 2027 节假日与补班
        assertFalse(service.isWorkDay(LocalDate.of(2026, 10, 1), cfg), "2026国庆应放假");
        assertFalse(service.isWorkDay(LocalDate.of(2027, 2, 7), cfg), "2027春节初一应放假");
        assertTrue(service.isWorkDay(LocalDate.of(2026, 10, 10), cfg), "2026国庆调休补班日应上班");

        // 大小周交替检验
        assertTrue(service.isWorkDay(LocalDate.of(2026, 3, 7), cfg), "锚点所在周周六应为大周上班");
        assertFalse(service.isWorkDay(LocalDate.of(2026, 3, 14), cfg), "隔周周六应为小周休息");

        // 单日覆盖优先于法定假日
        cfg.getDayOverrides().put("2026-10-01", "ot_20");
        assertTrue(service.isWorkDay(LocalDate.of(2026, 10, 1), cfg), "手动设为加班日应覆盖节假日");
    }

    @Test
    void checkInMessageReflectsConfiguredBonusAmount() {
        File storageFile = tempDir.resolve("salary-config.json").toFile();
        File legacyFile = tempDir.resolve("legacy-config.json").toFile();

        SalaryService service = new SalaryService(storageFile, legacyFile);
        service.init();
        service.getConfig().setCheckInBonus(50.0);

        Map<String, Object> res = service.checkInToday();
        String msg = String.valueOf(res.get("message"));
        assertTrue(msg.contains("+50 元"), "签到或提示文案应动态反映设置的奖金数额，实际为: " + msg);
    }

    @Test
    void skinServiceLoadsAll29SkinsFromSharedManifest() {
        SkinService skinService = new SkinService();
        List<SkinService.SkinInfo> skins = skinService.getAllSkins();
        assertEquals(29, skins.size(), "共享清单应准确加载全部 29 套皮肤专题");
        assertNotNull(skins.get(0).getThumbs(), "SkinInfo 应包含缩略图字段列表");
    }

    @Test
    void opacitySettingsPersistZeroAndComponentOverridesCorrectly() {
        File storageFile = tempDir.resolve("salary-config.json").toFile();
        File legacyFile = tempDir.resolve("legacy-config.json").toFile();

        SalaryService service = new SalaryService(storageFile, legacyFile);
        service.init();

        SalaryConfig.SkinConfig skin = service.getConfig().getSkinConfig();
        skin.setCardOpacity(0.0);
        skin.setGlassBlur(0);
        skin.setComponentOpacity(0.55);
        skin.setDialOpacity(0.40);
        skin.setNavOpacity(null);
        skin.setMotivationOpacity(0.82);
        service.updateConfig(service.getConfig());

        // 重新启动读取硬盘，确认 0 值、独立组件透明度和 null 跟随状态均精准保留
        SalaryService reloaded = new SalaryService(storageFile, legacyFile);
        reloaded.init();
        SalaryConfig.SkinConfig loadedSkin = reloaded.getConfig().getSkinConfig();
        assertEquals(0.0, loadedSkin.getCardOpacity(), 0.001, "0% 卡片背景浓度不应被重置");
        assertEquals(0, loadedSkin.getGlassBlur(), "0 像素无模糊度不应被重置");
        assertEquals(0.55, loadedSkin.getComponentOpacity(), 0.001);
        assertEquals(0.40, loadedSkin.getDialOpacity(), 0.001);
        assertNull(loadedSkin.getNavOpacity());
        assertEquals(0.82, loadedSkin.getMotivationOpacity(), 0.001);

        // 验证越界数值自动裁剪到安全范围
        loadedSkin.setComponentOpacity(0.05);
        loadedSkin.setGlassBlur(99);
        loadedSkin.setCardOpacity(-0.2);
        loadedSkin.setBgOverlayOpacity(1.2);
        loadedSkin.setNavOpacity(0.02);
        SalaryConfig clampedCfg = reloaded.updateConfig(reloaded.getConfig());
        SalaryConfig.SkinConfig clampedSkin = clampedCfg.getSkinConfig();
        assertEquals(0.15, clampedSkin.getComponentOpacity(), 0.001);
        assertEquals(24, clampedSkin.getGlassBlur());
        assertEquals(0.0, clampedSkin.getCardOpacity(), 0.001);
        assertEquals(0.6, clampedSkin.getBgOverlayOpacity(), 0.001);
        assertEquals(0.15, clampedSkin.getNavOpacity(), 0.001);
    }
}
