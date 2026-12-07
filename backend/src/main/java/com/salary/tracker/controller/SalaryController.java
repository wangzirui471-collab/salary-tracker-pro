package com.salary.tracker.controller;

import com.salary.tracker.model.SalaryConfig;
import com.salary.tracker.service.SalaryService;
import com.salary.tracker.service.SkinService;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import java.util.Map;

@RestController
@RequestMapping("/api")
@CrossOrigin(originPatterns = {"http://localhost:*", "http://127.0.0.1:*"})
public class SalaryController {

    private final SalaryService salaryService;
    private final SkinService skinService;

    public SalaryController(SalaryService salaryService, SkinService skinService) {
        this.salaryService = salaryService;
        this.skinService = skinService;
    }

    @GetMapping("/state")
    public Map<String, Object> getState() {
        return salaryService.getStatePayload();
    }

    @PutMapping("/config")
    public SalaryConfig updateConfig(@RequestBody SalaryConfig config) {
        return salaryService.updateConfig(config);
    }

    @PostMapping("/checkin")
    public Map<String, Object> checkInToday() {
        return salaryService.checkInToday();
    }

    @PostMapping("/checkin/toggle/{dateKey}")
    public Map<String, Object> toggleCheckInDate(@PathVariable String dateKey) {
        return salaryService.toggleCheckInDate(dateKey);
    }

    @PostMapping("/checkin/backfill")
    public SalaryConfig backfillMonthCheckIns() {
        return salaryService.backfillMonthCheckIns();
    }

    @PostMapping("/reset")
    public SalaryConfig resetDefault() {
        return salaryService.resetDefault();
    }

    @PostMapping("/reload")
    public Map<String, Object> reloadFromDisk() {
        return salaryService.reloadFromDisk();
    }

    @GetMapping("/skins")
    public List<SkinService.SkinInfo> getSkins() {
        return skinService.getAllSkins();
    }
}
