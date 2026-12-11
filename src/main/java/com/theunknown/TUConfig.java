package com.theunknown;

import net.minecraftforge.common.ForgeConfigSpec;

import java.util.List;

public final class TUConfig {
    public static final ForgeConfigSpec SPEC;

    public static final ForgeConfigSpec.BooleanValue SINKHOLES_ENABLED;
    public static final ForgeConfigSpec.DoubleValue UNDER_PLAYER_AVG_MINUTES;
    public static final ForgeConfigSpec.DoubleValue NEARBY_AVG_MINUTES;
    public static final ForgeConfigSpec.IntValue SINKHOLE_COOLDOWN_MINUTES;
    public static final ForgeConfigSpec.IntValue SINKHOLE_DEPTH;

    public static final ForgeConfigSpec.IntValue MIN_STAY_MINUTES;
    public static final ForgeConfigSpec.IntValue MAX_STAY_MINUTES;
    public static final ForgeConfigSpec.IntValue RETURN_MIN_DISTANCE;
    public static final ForgeConfigSpec.IntValue RETURN_MAX_DISTANCE;

    public static final ForgeConfigSpec.BooleanValue DISABLE_HOSTILES;
    public static final ForgeConfigSpec.BooleanValue FILTER_ANIMALS;
    public static final ForgeConfigSpec.ConfigValue<List<? extends String>> ALLOWED_ANIMALS;

    public static final ForgeConfigSpec.BooleanValue EVENTS_ENABLED;
    public static final ForgeConfigSpec.DoubleValue EVENTS_AVG_MINUTES;
    public static final ForgeConfigSpec.BooleanValue CREATURES_ENABLED;
    public static final ForgeConfigSpec.DoubleValue CREATURES_AVG_MINUTES_OVERWORLD;
    public static final ForgeConfigSpec.DoubleValue CREATURES_AVG_MINUTES_EMPTY;
    public static final ForgeConfigSpec.DoubleValue ATTACK_CHANCE;
    public static final ForgeConfigSpec.BooleanValue JUMPSCARES;
    public static final ForgeConfigSpec.BooleanValue FEAR_ENABLED;
    public static final ForgeConfigSpec.IntValue SLEEP_BLOCK_RADIUS;

    static {
        ForgeConfigSpec.Builder b = new ForgeConfigSpec.Builder();

        b.push("sinkholes");
        SINKHOLES_ENABLED = b.comment("Включить случайные провалы").define("enabled", true);
        UNDER_PLAYER_AVG_MINUTES = b.comment("Среднее время (мин) между провалами прямо под игроком. 0 = выключено")
                .defineInRange("underPlayerAverageMinutes", 90.0, 0.0, 100000.0);
        NEARBY_AVG_MINUTES = b.comment("Среднее время (мин) между провалами рядом с игроком. 0 = выключено")
                .defineInRange("nearbyAverageMinutes", 40.0, 0.0, 100000.0);
        SINKHOLE_COOLDOWN_MINUTES = b.comment("Минимальная пауза после провала/возвращения (мин)")
                .defineInRange("cooldownMinutes", 20, 0, 10000);
        SINKHOLE_DEPTH = b.comment("Глубина провала в блоках")
                .defineInRange("depth", 10, 4, 40);
        b.pop();

        b.push("the_empty");
        MIN_STAY_MINUTES = b.comment("Минимальное время в THE EMPTY (мин)").defineInRange("minStayMinutes", 3, 1, 10000);
        MAX_STAY_MINUTES = b.comment("Максимальное время в THE EMPTY (мин)").defineInRange("maxStayMinutes", 15, 1, 10000);
        RETURN_MIN_DISTANCE = b.comment("Мин. расстояние точки возвращения от места провала")
                .defineInRange("returnMinDistance", 150, 0, 100000);
        RETURN_MAX_DISTANCE = b.comment("Макс. расстояние точки возвращения от места провала")
                .defineInRange("returnMaxDistance", 800, 0, 100000);
        b.pop();

        b.push("overworld");
        DISABLE_HOSTILES = b.comment("Отключить обычных враждебных мобов в обычном мире")
                .define("disableHostiles", true);
        FILTER_ANIMALS = b.comment("Оставить только разрешённых животных")
                .define("filterAnimals", true);
        ALLOWED_ANIMALS = b.comment("Разрешённые животные")
                .defineList("allowedAnimals", List.of("minecraft:cow", "minecraft:sheep", "minecraft:pig"),
                        o -> o instanceof String);
        b.pop();

        b.push("horror");
        EVENTS_ENABLED = b.comment("Случайные события: шаги, звуки, тишина, чат, следы, двери, галлюцинации, силуэты")
                .define("eventsEnabled", true);
        EVENTS_AVG_MINUTES = b.comment("Среднее время (мин) между событиями при нулевом страхе в обычном мире")
                .defineInRange("eventsAverageMinutes", 8.0, 0.0, 100000.0);
        CREATURES_ENABLED = b.comment("Появление Herobrine, Headless Steve и The Unknown").define("creaturesEnabled", true);
        CREATURES_AVG_MINUTES_OVERWORLD = b.comment("Среднее время (мин) между появлениями существ в обычном мире ночью")
                .defineInRange("creaturesAverageMinutesOverworld", 25.0, 0.0, 100000.0);
        CREATURES_AVG_MINUTES_EMPTY = b.comment("Среднее время (мин) между появлениями существ в THE EMPTY")
                .defineInRange("creaturesAverageMinutesEmpty", 6.0, 0.0, 100000.0);
        ATTACK_CHANCE = b.comment("Шанс, что существо нападёт (0..1). Растёт со страхом")
                .defineInRange("attackChance", 0.03, 0.0, 1.0);
        JUMPSCARES = b.comment("Скримеры (резкое лицо на весь экран и громкий звук)").define("jumpscares", true);
        FEAR_ENABLED = b.comment("Скрытый уровень страха").define("fearEnabled", true);
        SLEEP_BLOCK_RADIUS = b.comment("Нельзя спать, если существо ближе этого расстояния")
                .defineInRange("sleepBlockRadius", 64, 0, 512);
        b.pop();

        SPEC = b.build();
    }

    private TUConfig() {}
}
