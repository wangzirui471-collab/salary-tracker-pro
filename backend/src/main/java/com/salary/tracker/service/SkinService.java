package com.salary.tracker.service;

import org.springframework.core.io.Resource;
import org.springframework.core.io.support.PathMatchingResourcePatternResolver;
import org.springframework.stereotype.Service;

import java.util.*;

@Service
public class SkinService {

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
        // 全球经典壁纸 TOP 精选
        list.add(buildSkin("global_toplist", "全球高赞壁纸榜 TOP", "全球经典", "global", "#38bdf8", "#fbbf24", "年度精选", List.of("global_toplist")));
        list.add(buildSkin("global_nature", "经典自然风光（旷野山湖）", "全球经典", "global", "#34d399", "#38bdf8", "呼吸感大片", List.of("global_nature")));
        list.add(buildSkin("global_ghibli", "宫崎骏与新海诚云海", "全球经典", "global", "#60a5fa", "#34d399", "治愈动画", List.of("global_ghibli")));
        list.add(buildSkin("global_space", "星际穿越与极光星空", "全球经典", "global", "#a78bfa", "#38bdf8", "深邃宇宙", List.of("global_space")));
        list.add(buildSkin("global_cyber_art", "赛博雨夜与浮世绘极简", "全球经典", "global", "#f43f5e", "#22d3ee", "艺术美学", List.of("global_cyber_art")));

        // 动漫与漫威主题
        list.add(buildSkin("maltese", "线条小狗", "治愈萌宠", "anime", "#fbbf24", "#f472b6", "软萌日常", List.of("maltese")));
        list.add(buildSkin("shinchan", "蜡笔小新", "经典动漫", "anime", "#f43f5e", "#fbbf24", "春日部防卫队", List.of("shinchan")));
        list.add(buildSkin("gugugaga", "咕咕嘎嘎", "二次元热梗", "anime", "#38bdf8", "#818cf8", "企鹅高松灯", List.of("gugugaga")));
        list.add(buildSkin("naruto", "火影忍者", "热血动漫", "anime", "#f97316", "#facc15", "木叶村", List.of("naruto")));
        list.add(buildSkin("conan", "名侦探柯南", "推理经典", "anime", "#3b82f6", "#ef4444", "真相只有一个", List.of("conan")));
        list.add(buildSkin("naiwa", "奶蛙", "魔性萌物", "anime", "#4ade80", "#facc15", "丑萌顶流", List.of("naiwa")));
        list.add(buildSkin("onepiece", "海贼王", "热血航海", "anime", "#ef4444", "#fbbf24", "草帽一伙", List.of("onepiece")));

        // 复仇者联盟全员合集 + 5 位指定角色独立皮肤
        list.add(buildSkin("avengers_all", "复仇者联盟 · 全员轮播", "漫威英雄", "anime", "#38bdf8", "#a855f7", "英雄集结",
                List.of("avengers_ironman", "avengers_strange", "avengers_hulk", "avengers_rocket", "avengers_thanos")));
        list.add(buildSkin("avengers_thanos", "复仇者联盟 · 灭霸", "漫威角色", "anime", "#a855f7", "#fbbf24", "无限手套", List.of("avengers_thanos")));
        list.add(buildSkin("avengers_rocket", "复仇者联盟 · 小浣熊", "漫威角色", "anime", "#f97316", "#38bdf8", "火箭浣熊", List.of("avengers_rocket")));
        list.add(buildSkin("avengers_ironman", "复仇者联盟 · 钢铁侠", "漫威角色", "anime", "#ef4444", "#fbbf24", "马克战甲", List.of("avengers_ironman")));
        list.add(buildSkin("avengers_strange", "复仇者联盟 · 奇异博士", "漫威角色", "anime", "#f59e0b", "#38bdf8", "至尊法师", List.of("avengers_strange")));
        list.add(buildSkin("avengers_hulk", "复仇者联盟 · 绿巨人", "漫威角色", "anime", "#22c55e", "#84cc16", "浩克", List.of("avengers_hulk")));
        return list;
    }

    private SkinInfo buildSkin(String id, String name, String category, String group, String accent, String secondary, String badge, List<String> folders) {
        List<String> urls = new ArrayList<>();
        for (String folder : folders) {
            urls.addAll(scanWallpapers(folder));
        }
        return new SkinInfo(id, name, category, group, accent, secondary, badge, urls);
    }

    private List<String> scanWallpapers(String folder) {
        List<String> urls = new ArrayList<>();
        try {
            Resource[] resources = resolver.getResources("classpath:/static/wallpapers/" + folder + "/*");
            Arrays.sort(resources, Comparator.comparing(r -> Objects.requireNonNullElse(r.getFilename(), "")));
            for (Resource r : resources) {
                String filename = r.getFilename();
                if (filename != null && (filename.endsWith(".jpg") || filename.endsWith(".png") || filename.endsWith(".webp"))) {
                    urls.add("/wallpapers/" + folder + "/" + filename);
                }
            }
        } catch (Exception ignored) {
        }
        return urls;
    }
}
