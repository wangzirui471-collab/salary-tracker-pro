package com.salary.tracker.service;

import org.springframework.core.io.Resource;
import org.springframework.core.io.support.PathMatchingResourcePatternResolver;
import org.springframework.stereotype.Service;

import java.util.*;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

@Service
public class SkinService {

    private static final String WALLPAPER_VERSION = "?v=6";
    private static final Pattern TRAILING_NUMBER = Pattern.compile("(\\d+)(?=\\.[^.]+$)");

    public static class SkinInfo {
        private String id;
        private String name;
        private String category;
        private String group;
        private String accentColor;
        private String secondaryColor;
        private String badgeText;
        private List<String> wallpapers;

        public SkinInfo(String id, String name, String category, String group, String accentColor, String secondaryColor, String badgeText, List<String> wallpapers) {
            this.id = id;
            this.name = name;
            this.category = category;
            this.group = group;
            this.accentColor = accentColor;
            this.secondaryColor = secondaryColor;
            this.badgeText = badgeText;
            this.wallpapers = wallpapers;
        }

        public String getId() { return id; }
        public String getName() { return name; }
        public String getCategory() { return category; }
        public String getGroup() { return group; }
        public String getAccentColor() { return accentColor; }
        public String getSecondaryColor() { return secondaryColor; }
        public String getBadgeText() { return badgeText; }
        public List<String> getWallpapers() { return wallpapers; }
    }

    private final PathMatchingResourcePatternResolver resolver = new PathMatchingResourcePatternResolver();

    public List<SkinInfo> getAllSkins() {
        List<SkinInfo> list = new ArrayList<>();

        // 分组 1：热门精选专题（美女、超跑、风景、旅游、经典）
        list.add(buildSkin("beauty_aesthetic", "绝美光影与氛围感美女", "高颜值人像", "featured", "#f472b6", "#c084fc", "高赞颜值", List.of("beauty_aesthetic")));
        list.add(buildSkin("supercar", "炫酷超跑与性能名车", "极速座驾", "featured", "#f43f5e", "#fb923c", "性能怪兽", List.of("supercar")));
        list.add(buildSkin("scenery_hd", "震撼绝美自然风景", "大片风光", "featured", "#10b981", "#38bdf8", "壁纸殿堂", List.of("scenery_hd")));
        list.add(buildSkin("travel_world", "全球梦中旅游胜地", "环球旅行", "featured", "#0ea5e9", "#f59e0b", "治愈远方", List.of("travel_world")));
        list.add(buildSkin("classic_iconic", "全球传奇经典名作", "经典殿堂", "featured", "#8b5cf6", "#38bdf8", "万赞封神", List.of("classic_iconic")));

        // 分组 2：爆款国漫与热血动漫（含斗破苍穹、鬼灭之刃及全套焕新）
        list.add(buildSkin("btth", "斗破苍穹", "巅峰国漫", "anime_hot", "#f97316", "#ef4444", "异火燃魂", List.of("btth")));
        list.add(buildSkin("demon_slayer", "鬼灭之刃", "高燃日漫", "anime_hot", "#06b6d4", "#f43f5e", "全集中呼吸", List.of("demon_slayer")));
        list.add(buildSkin("onepiece", "海贼王", "热血航海", "anime_hot", "#ef4444", "#fbbf24", "草帽一伙", List.of("onepiece")));
        list.add(buildSkin("naruto", "火影忍者", "热血经典", "anime_hot", "#f97316", "#facc15", "木叶疾风", List.of("naruto")));
        list.add(buildSkin("conan", "名侦探柯南", "推理经典", "anime_hot", "#3b82f6", "#ef4444", "月下魔术", List.of("conan")));
        list.add(buildSkin("shinchan", "蜡笔小新", "治愈日常", "anime_hot", "#f43f5e", "#fbbf24", "春日部时光", List.of("shinchan")));

        // 分组 3：复仇者联盟漫威史诗全系升级
        list.add(buildSkin("avengers_all", "复仇者联盟 · 全员轮播", "漫威英雄", "marvel", "#38bdf8", "#a855f7", "终局集结",
                List.of("avengers_team", "avengers_ironman", "avengers_strange", "avengers_hulk", "avengers_rocket", "avengers_thanos")));
        list.add(buildSkin("avengers_ironman", "复仇者联盟 · 钢铁侠", "漫威角色", "marvel", "#ef4444", "#fbbf24", "马克战甲", List.of("avengers_ironman")));
        list.add(buildSkin("avengers_thanos", "复仇者联盟 · 灭霸", "漫威角色", "marvel", "#a855f7", "#fbbf24", "无限手套", List.of("avengers_thanos")));
        list.add(buildSkin("avengers_strange", "复仇者联盟 · 奇异博士", "漫威角色", "marvel", "#f59e0b", "#38bdf8", "至尊法师", List.of("avengers_strange")));
        list.add(buildSkin("avengers_hulk", "复仇者联盟 · 绿巨人", "漫威角色", "marvel", "#22c55e", "#84cc16", "战神浩克", List.of("avengers_hulk")));
        list.add(buildSkin("avengers_rocket", "复仇者联盟 · 小浣熊", "漫威角色", "marvel", "#f97316", "#38bdf8", "火箭浣熊", List.of("avengers_rocket")));

        // 分组 4：全球经典高赞壁纸榜与治愈萌宠
        list.add(buildSkin("global_toplist", "全球高赞壁纸榜 TOP", "全球经典", "global", "#38bdf8", "#fbbf24", "年度精选", List.of("global_toplist")));
        list.add(buildSkin("global_nature", "经典自然风光（旷野山湖）", "全球经典", "global", "#34d399", "#38bdf8", "呼吸感大片", List.of("global_nature")));
        list.add(buildSkin("global_ghibli", "宫崎骏与新海诚云海", "全球经典", "global", "#60a5fa", "#34d399", "治愈动画", List.of("global_ghibli")));
        list.add(buildSkin("global_space", "星际穿越与极光星空", "全球经典", "global", "#a78bfa", "#38bdf8", "深邃宇宙", List.of("global_space")));
        list.add(buildSkin("global_cyber_art", "赛博雨夜与浮世绘极简", "全球经典", "global", "#f43f5e", "#22d3ee", "艺术美学", List.of("global_cyber_art")));
        list.add(buildSkin("maltese", "线条小狗", "治愈萌宠", "cute", "#fbbf24", "#f472b6", "软萌日常", List.of("maltese")));
        list.add(buildSkin("gugugaga", "咕咕嘎嘎", "二次元热梗", "cute", "#38bdf8", "#818cf8", "企鹅高松灯", List.of("gugugaga")));
        list.add(buildSkin("naiwa", "奶蛙", "治愈萌物", "cute", "#4ade80", "#facc15", "可爱萌蛙", List.of("naiwa")));

        return list;
    }

    private SkinInfo buildSkin(String id, String name, String category, String group, String accent, String secondary, String badge, List<String> folders) {
        List<String> urls = new ArrayList<>();
        for (String folder : folders) {
            urls.addAll(scanWallpapers(folder));
        }
        return new SkinInfo(id, name, category, group, accent, secondary, badge, urls);
    }

    private int extractTrailingNumber(String filename) {
        if (filename == null) return Integer.MAX_VALUE;
        Matcher m = TRAILING_NUMBER.matcher(filename);
        if (m.find()) {
            try {
                return Integer.parseInt(m.group(1));
            } catch (NumberFormatException ignored) {
            }
        }
        return Integer.MAX_VALUE;
    }

    private List<String> scanWallpapers(String folder) {
        List<String> urls = new ArrayList<>();
        try {
            Resource[] resources = resolver.getResources("classpath:/static/wallpapers/" + folder + "/*");
            Arrays.sort(resources, Comparator
                    .comparingInt((Resource r) -> extractTrailingNumber(r.getFilename()))
                    .thenComparing(r -> Objects.requireNonNullElse(r.getFilename(), "")));
            for (Resource r : resources) {
                String filename = r.getFilename();
                if (filename != null && (filename.endsWith(".jpg") || filename.endsWith(".jpeg") || filename.endsWith(".png") || filename.endsWith(".webp"))) {
                    urls.add("/wallpapers/" + folder + "/" + filename + WALLPAPER_VERSION);
                }
            }
        } catch (Exception ignored) {
        }
        return urls;
    }
}
