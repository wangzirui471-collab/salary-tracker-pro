package com.salary.tracker.service;

import com.fasterxml.jackson.annotation.JsonIgnoreProperties;
import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.core.io.ClassPathResource;
import org.springframework.core.io.Resource;
import org.springframework.core.io.support.PathMatchingResourcePatternResolver;
import org.springframework.stereotype.Service;

import java.io.InputStream;
import java.util.*;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

@Service
public class SkinService {

    private static final Logger log = LoggerFactory.getLogger(SkinService.class);
    private static final String WALLPAPER_VERSION = "?v=9";
    private static final Pattern TRAILING_NUMBER = Pattern.compile("(\\d+)(?=\\.[^.]+$)");

    @JsonIgnoreProperties(ignoreUnknown = true)
    public static class SkinManifestItem {
        private String id;
        private String name;
        private String category;
        private String group;
        private String accentColor;
        private String secondaryColor;
        private String badgeText;
        private List<String> folders = new ArrayList<>();

        public String getId() { return id; }
        public void setId(String id) { this.id = id; }
        public String getName() { return name; }
        public void setName(String name) { this.name = name; }
        public String getCategory() { return category; }
        public void setCategory(String category) { this.category = category; }
        public String getGroup() { return group; }
        public void setGroup(String group) { this.group = group; }
        public String getAccentColor() { return accentColor; }
        public void setAccentColor(String accentColor) { this.accentColor = accentColor; }
        public String getSecondaryColor() { return secondaryColor; }
        public void setSecondaryColor(String secondaryColor) { this.secondaryColor = secondaryColor; }
        public String getBadgeText() { return badgeText; }
        public void setBadgeText(String badgeText) { this.badgeText = badgeText; }
        public List<String> getFolders() { return folders; }
        public void setFolders(List<String> folders) { this.folders = folders; }
    }

    public static class SkinInfo {
        private String id;
        private String name;
        private String category;
        private String group;
        private String accentColor;
        private String secondaryColor;
        private String badgeText;
        private List<String> wallpapers;
        private List<String> thumbs;

        public SkinInfo(String id, String name, String category, String group,
                        String accentColor, String secondaryColor, String badgeText,
                        List<String> wallpapers, List<String> thumbs) {
            this.id = id;
            this.name = name;
            this.category = category;
            this.group = group;
            this.accentColor = accentColor;
            this.secondaryColor = secondaryColor;
            this.badgeText = badgeText;
            this.wallpapers = wallpapers;
            this.thumbs = thumbs;
        }

        public String getId() { return id; }
        public String getName() { return name; }
        public String getCategory() { return category; }
        public String getGroup() { return group; }
        public String getAccentColor() { return accentColor; }
        public String getSecondaryColor() { return secondaryColor; }
        public String getBadgeText() { return badgeText; }
        public List<String> getWallpapers() { return wallpapers; }
        public List<String> getThumbs() { return thumbs; }
    }

    private final PathMatchingResourcePatternResolver resolver = new PathMatchingResourcePatternResolver();
    private final ObjectMapper objectMapper = new ObjectMapper();

    public List<SkinInfo> getAllSkins() {
        List<SkinManifestItem> manifest = loadManifest();
        List<SkinInfo> list = new ArrayList<>();
        for (SkinManifestItem item : manifest) {
            list.add(buildSkin(item));
        }
        return list;
    }

    private List<SkinManifestItem> loadManifest() {
        try {
            ClassPathResource res = new ClassPathResource("shared/skins-manifest.json");
            try (InputStream is = res.getInputStream()) {
                return objectMapper.readValue(is, new TypeReference<List<SkinManifestItem>>() {});
            }
        } catch (Exception e) {
            log.error("加载皮肤清单 shared/skins-manifest.json 失败: {}", e.getMessage(), e);
            return Collections.emptyList();
        }
    }

    private SkinInfo buildSkin(SkinManifestItem item) {
        List<String> urls = new ArrayList<>();
        List<String> thumbUrls = new ArrayList<>();
        List<String> folders = item.getFolders() == null ? Collections.emptyList() : item.getFolders();
        for (String folder : folders) {
            scanWallpapers(folder, urls, thumbUrls);
        }
        return new SkinInfo(
                item.getId(),
                item.getName(),
                item.getCategory(),
                item.getGroup(),
                item.getAccentColor(),
                item.getSecondaryColor(),
                item.getBadgeText(),
                urls,
                thumbUrls
        );
    }

    private int extractTrailingNumber(String filename) {
        if (filename == null) return Integer.MAX_VALUE;
        Matcher m = TRAILING_NUMBER.matcher(filename);
        if (m.find()) {
            try {
                return Integer.parseInt(m.group(1));
            } catch (NumberFormatException ignored) {
                return Integer.MAX_VALUE;
            }
        }
        return Integer.MAX_VALUE;
    }

    private void scanWallpapers(String folder, List<String> urls, List<String> thumbUrls) {
        try {
            Resource[] resources = resolver.getResources("classpath:/static/wallpapers/" + folder + "/*");
            Arrays.sort(resources, Comparator
                    .comparingInt((Resource r) -> extractTrailingNumber(r.getFilename()))
                    .thenComparing(r -> Objects.requireNonNullElse(r.getFilename(), "")));
            for (Resource r : resources) {
                String filename = r.getFilename();
                if (filename != null && (filename.endsWith(".jpg") || filename.endsWith(".jpeg")
                        || filename.endsWith(".png") || filename.endsWith(".webp"))) {
                    String fullUrl = "/wallpapers/" + folder + "/" + filename + WALLPAPER_VERSION;
                    urls.add(fullUrl);
                    Resource thumbRes = resolver.getResource("classpath:/static/wallpapers_thumbs/" + folder + "/" + filename);
                    if (thumbRes.exists()) {
                        thumbUrls.add("/wallpapers_thumbs/" + folder + "/" + filename + WALLPAPER_VERSION);
                    } else {
                        thumbUrls.add(fullUrl);
                    }
                }
            }
        } catch (Exception e) {
            log.warn("扫描皮肤目录 {} 失败: {}", folder, e.getMessage());
        }
    }
}
