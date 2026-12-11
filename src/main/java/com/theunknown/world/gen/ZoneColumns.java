package com.theunknown.world.gen;

import net.minecraft.core.Direction;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.CarvedPumpkinBlock;
import net.minecraft.world.level.block.DoorBlock;
import net.minecraft.world.level.block.LeavesBlock;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.block.state.properties.DoubleBlockHalf;

import java.util.Arrays;

/**
 * Построение одной колонны блоков для каждой из пяти зон.
 * Всё детерминировано от координат: один и тот же блок всегда генерируется одинаково.
 * Поверхность — Y=64, игрок стоит на Y=65.
 */
public final class ZoneColumns {
    public static final int HEIGHT = 100;
    public static final int FLOOR = 64;

    // общие
    private static final BlockState BEDROCK = Blocks.BEDROCK.defaultBlockState();
    private static final BlockState STONE = Blocks.STONE.defaultBlockState();
    private static final BlockState DIRT = Blocks.DIRT.defaultBlockState();
    private static final BlockState GRASS = Blocks.GRASS_BLOCK.defaultBlockState();
    private static final BlockState COARSE = Blocks.COARSE_DIRT.defaultBlockState();
    private static final BlockState DEAD_BUSH = Blocks.DEAD_BUSH.defaultBlockState();
    private static final BlockState COBWEB = Blocks.COBWEB.defaultBlockState();
    private static final BlockState SMOOTH_STONE = Blocks.SMOOTH_STONE.defaultBlockState();

    // поля
    private static final BlockState FENCE = Blocks.DARK_OAK_FENCE.defaultBlockState();
    private static final BlockState HAY = Blocks.HAY_BLOCK.defaultBlockState();
    private static final BlockState MOSSY = Blocks.MOSSY_COBBLESTONE.defaultBlockState();

    // город
    private static final BlockState ASPHALT = Blocks.GRAY_CONCRETE.defaultBlockState();
    private static final BlockState ROAD_CRACK = Blocks.COBBLESTONE.defaultBlockState();
    private static final BlockState ROAD_PATCH = Blocks.ANDESITE.defaultBlockState();
    private static final BlockState ROAD_LINE = Blocks.YELLOW_TERRACOTTA.defaultBlockState();
    private static final BlockState LANTERN = Blocks.LANTERN.defaultBlockState();
    private static final BlockState YARD_FENCE = Blocks.SPRUCE_FENCE.defaultBlockState();
    private static final BlockState HOUSE_FLOOR = Blocks.DARK_OAK_PLANKS.defaultBlockState();
    private static final BlockState ROOF = Blocks.DEEPSLATE_TILES.defaultBlockState();
    private static final BlockState WINDOW = Blocks.GRAY_STAINED_GLASS.defaultBlockState();
    private static final BlockState BOOKSHELF = Blocks.BOOKSHELF.defaultBlockState();
    private static final BlockState[] HOUSE_WALLS = {
            Blocks.BRICKS.defaultBlockState(),
            Blocks.STONE_BRICKS.defaultBlockState(),
            Blocks.SPRUCE_PLANKS.defaultBlockState(),
            Blocks.WHITE_TERRACOTTA.defaultBlockState()
    };

    // жёлтые залы
    private static final BlockState H_FLOOR = Blocks.YELLOW_TERRACOTTA.defaultBlockState();
    private static final BlockState H_STAIN = Blocks.BROWN_TERRACOTTA.defaultBlockState();
    private static final BlockState H_WALL = Blocks.SMOOTH_SANDSTONE.defaultBlockState();
    private static final BlockState H_BASE = Blocks.CUT_SANDSTONE.defaultBlockState();
    private static final BlockState H_CEIL = Blocks.WHITE_TERRACOTTA.defaultBlockState();
    private static final BlockState H_LIGHT = Blocks.OCHRE_FROGLIGHT.defaultBlockState();

    // лес
    private static final BlockState PODZOL = Blocks.PODZOL.defaultBlockState();
    private static final BlockState MUD = Blocks.MUD.defaultBlockState();
    private static final BlockState ROOTED = Blocks.ROOTED_DIRT.defaultBlockState();
    private static final BlockState MUSHROOM = Blocks.BROWN_MUSHROOM.defaultBlockState();
    private static final BlockState[] LOGS = {Blocks.DARK_OAK_LOG.defaultBlockState(), Blocks.SPRUCE_LOG.defaultBlockState()};
    private static final BlockState[] LEAVES = {
            Blocks.DARK_OAK_LEAVES.defaultBlockState().setValue(LeavesBlock.PERSISTENT, true),
            Blocks.SPRUCE_LEAVES.defaultBlockState().setValue(LeavesBlock.PERSISTENT, true)
    };

    // парковки
    private static final BlockState B_FLOOR = Blocks.GRAY_CONCRETE.defaultBlockState();
    private static final BlockState B_STAIN = Blocks.BLACK_CONCRETE.defaultBlockState();
    private static final BlockState B_LINE = Blocks.WHITE_CONCRETE.defaultBlockState();
    private static final BlockState B_PILLAR = Blocks.LIGHT_GRAY_CONCRETE.defaultBlockState();
    private static final BlockState B_STRIPE = Blocks.YELLOW_CONCRETE.defaultBlockState();
    private static final BlockState B_CEIL = Blocks.SMOOTH_STONE.defaultBlockState();
    private static final BlockState B_LIGHT = Blocks.SEA_LANTERN.defaultBlockState();

    private ZoneColumns() {}

    public static void fill(int x, int z, BlockState[] c) {
        Arrays.fill(c, null);
        c[0] = BEDROCK;
        for (int y = 1; y < 60; y++) c[y] = STONE;
        switch (Zone.at(x, z)) {
            case EMPTY_FIELDS -> fields(x, z, c);
            case DEAD_TOWN -> town(x, z, c);
            case YELLOW_HALLS -> halls(x, z, c);
            case FORGOTTEN_FOREST -> forest(x, z, c);
            case BELOW -> below(x, z, c);
        }
    }

    // ---------------------------------------------------------------- EMPTY FIELDS

    private static void fields(int x, int z, BlockState[] c) {
        for (int y = 60; y < FLOOR; y++) c[y] = DIRT;
        c[FLOOR] = Zone.roll(x, z, 11) < 2 ? COARSE : GRASS;

        // Редкие одинокие предметы посреди пустоты.
        final int cell = 31;
        int gx = Math.floorDiv(x, cell), gz = Math.floorDiv(z, cell);
        long h = Zone.hash(gx, gz, 21);
        if (h % 100 >= 14) return;
        int px = gx * cell + 4 + (int) ((h >> 8) % 23);
        int pz = gz * cell + 4 + (int) ((h >> 16) % 23);
        if (x != px || z != pz) return;
        Direction facing = Direction.from2DDataValue((int) ((h >> 32) & 3));
        switch ((int) ((h >> 24) % 6)) {
            case 0 -> { // одинокая дверь
                BlockState door = Blocks.OAK_DOOR.defaultBlockState().setValue(DoorBlock.FACING, facing);
                c[65] = door.setValue(DoorBlock.HALF, DoubleBlockHalf.LOWER);
                c[66] = door.setValue(DoorBlock.HALF, DoubleBlockHalf.UPPER);
            }
            case 1 -> { c[FLOOR] = COARSE; c[65] = DEAD_BUSH; }
            case 2 -> { c[65] = FENCE; c[66] = FENCE; c[67] = FENCE; }
            case 3 -> c[65] = MOSSY;
            case 4 -> c[65] = HAY;
            default -> c[65] = Blocks.CARVED_PUMPKIN.defaultBlockState().setValue(CarvedPumpkinBlock.FACING, facing);
        }
    }

    // ---------------------------------------------------------------- DEAD TOWN

    private static final int BLOCK = 28;

    private static void town(int x, int z, BlockState[] c) {
        c[60] = STONE; c[61] = STONE; c[62] = DIRT; c[63] = DIRT;
        int lx = Math.floorMod(x, BLOCK), lz = Math.floorMod(z, BLOCK);

        // Дороги
        boolean roadX = lx < 5, roadZ = lz < 5;
        if (roadX || roadZ) {
            int r = Zone.roll(x, z, 31);
            BlockState s = r < 4 ? ROAD_CRACK : r < 7 ? ROAD_PATCH : ASPHALT;
            if (roadX && !roadZ && lx == 2 && Math.floorMod(z, 4) < 2) s = ROAD_LINE;
            if (roadZ && !roadX && lz == 2 && Math.floorMod(x, 4) < 2) s = ROAD_LINE;
            c[FLOOR] = s;
            return;
        }

        // Тротуары и фонари
        if (lx == 5 || lx == 27 || lz == 5 || lz == 27) {
            c[FLOOR] = SMOOTH_STONE;
            if ((lx == 5 && Math.floorMod(lz, 10) == 8) || (lz == 5 && Math.floorMod(lx, 10) == 8)) {
                c[65] = FENCE; c[66] = FENCE; c[67] = FENCE;
                if (Zone.roll(x, z, 33) < 25) c[68] = LANTERN; // большинство фонарей не горит
            }
            return;
        }

        // Участок
        c[FLOOR] = GRASS;
        long h = Zone.hash(Math.floorDiv(x, BLOCK), Math.floorDiv(z, BLOCK), 41);
        if (h % 100 < 14) { // пустой участок
            int r = Zone.roll(x, z, 43);
            if (r < 3) c[65] = DEAD_BUSH;
            else if (r < 6) c[FLOOR] = COARSE;
            return;
        }

        int w = 9 + (int) ((h >> 7) % 6);
        int d = 9 + (int) ((h >> 13) % 6);
        int hx0 = 7 + (int) ((h >> 19) % (19 - w + 1));
        int hz0 = 7 + (int) ((h >> 27) % (19 - d + 1));
        int hx1 = hx0 + w - 1, hz1 = hz0 + d - 1;

        if (lx < hx0 || lx > hx1 || lz < hz0 || lz > hz1) { // двор
            boolean fenced = (h >> 35) % 3 == 0;
            if (fenced && (lx == 6 || lx == 26 || lz == 6 || lz == 26) && lx != 16 && lz != 16
                    && Zone.roll(x, z, 45) < 70) {
                c[65] = YARD_FENCE;
            } else if (Zone.roll(x, z, 47) < 2) {
                c[65] = DEAD_BUSH;
            }
            return;
        }

        int height = 4 + (int) ((h >> 40) & 1);
        int roofY = 65 + height;
        BlockState wall = HOUSE_WALLS[(int) ((h >> 42) % HOUSE_WALLS.length)];
        c[FLOOR] = HOUSE_FLOOR;
        c[roofY] = ROOF;

        boolean edgeX = lx == hx0 || lx == hx1;
        boolean edgeZ = lz == hz0 || lz == hz1;
        if (edgeX || edgeZ) {
            for (int y = 65; y < roofY; y++) c[y] = wall;
            if (edgeX && edgeZ) return; // угол
            int doorX = (hx0 + hx1) / 2;
            if (lz == hz0 && lx == doorX) { // пустой дверной проём
                c[65] = null;
                c[66] = null;
                return;
            }
            int along = edgeZ ? lx - hx0 : lz - hz0;
            if (along % 3 == 1) {
                boolean broken = Zone.roll(x, z, 49) < 25;
                c[66] = broken ? null : WINDOW;
                c[67] = broken ? null : WINDOW;
            }
            return;
        }

        // Внутри дома — темно и пусто
        boolean innerCorner = (lx == hx0 + 1 || lx == hx1 - 1) && (lz == hz0 + 1 || lz == hz1 - 1);
        int r = Zone.roll(x, z, 51);
        if (innerCorner && r < 60) c[roofY - 1] = COBWEB;
        else if (lx == hx0 + 1 && r < 18) { c[65] = BOOKSHELF; c[66] = BOOKSHELF; }
        else if (r < 2) c[65] = COBWEB;
    }

    // ---------------------------------------------------------------- YELLOW HALLS

    private static final int H_CELL = 7;

    private static void halls(int x, int z, BlockState[] c) {
        for (int y = 60; y < FLOOR; y++) c[y] = SMOOTH_STONE;
        c[FLOOR] = Zone.roll(x, z, 59) < 5 ? H_STAIN : H_FLOOR;

        int cx = Math.floorMod(x, H_CELL), cz = Math.floorMod(z, H_CELL);
        int gx = Math.floorDiv(x, H_CELL), gz = Math.floorDiv(z, H_CELL);
        boolean wall;
        if (cx == 0 && cz == 0) {
            wall = true;
        } else if (cx == 0) {
            wall = Zone.roll(gx, gz, 61) < 46 && !(Zone.roll(gx, gz, 63) < 35 && (cz == 3 || cz == 4));
        } else if (cz == 0) {
            wall = Zone.roll(gx, gz, 62) < 46 && !(Zone.roll(gx, gz, 64) < 35 && (cx == 3 || cx == 4));
        } else {
            wall = cx == 3 && cz == 3 && Zone.roll(gx, gz, 65) < 8;
        }
        if (wall) {
            c[65] = H_BASE;
            for (int y = 66; y <= 68; y++) c[y] = H_WALL;
        }
        boolean lightOn = Zone.roll(gx, gz, 66) < 72;
        c[69] = (!wall && lightOn && cz == 3 && (cx == 3 || cx == 4)) ? H_LIGHT : H_CEIL;
        for (int y = 70; y <= 72; y++) c[y] = SMOOTH_STONE;
    }

    // ---------------------------------------------------------------- FORGOTTEN FOREST

    private static final int T_CELL = 6;

    private static void forest(int x, int z, BlockState[] c) {
        for (int y = 60; y < FLOOR; y++) c[y] = DIRT;
        int r = Zone.roll(x, z, 71);
        c[FLOOR] = r < 45 ? PODZOL : r < 75 ? COARSE : r < 88 ? GRASS : r < 95 ? MUD : ROOTED;

        int gx = Math.floorDiv(x, T_CELL), gz = Math.floorDiv(z, T_CELL);
        for (int dx = -1; dx <= 1; dx++) {
            for (int dz = -1; dz <= 1; dz++) {
                long h = Zone.hash(gx + dx, gz + dz, 77);
                if (h % 100 >= 78) continue;
                int tx = (gx + dx) * T_CELL + 1 + (int) ((h >> 8) % 4);
                int tz = (gz + dz) * T_CELL + 1 + (int) ((h >> 12) % 4);
                int top = FLOOR + 10 + (int) ((h >> 16) % 15);
                boolean leafy = (h >> 24) % 100 < 70;
                int kind = (int) ((h >> 32) & 1);
                int ax = Math.abs(x - tx), az = Math.abs(z - tz);
                if (ax == 0 && az == 0) {
                    for (int y = 65; y <= top; y++) c[y] = LOGS[kind];
                    if (leafy) c[top + 1] = LEAVES[kind];
                } else if (leafy && ax <= 2 && az <= 2 && !(ax == 2 && az == 2)) {
                    for (int y = top - 2; y <= top; y++) {
                        if (c[y] == null && Zone.roll(x * 31 + y, z, 73) < 75) c[y] = LEAVES[kind];
                    }
                }
            }
        }

        if (c[65] == null) {
            int g = Zone.roll(x, z, 75);
            if (g < 3) c[65] = DEAD_BUSH;
            else if (g < 5) c[65] = MUSHROOM;
            else if (g == 5) c[65] = COBWEB;
        }
    }

    // ---------------------------------------------------------------- BELOW

    private static void below(int x, int z, BlockState[] c) {
        for (int y = 60; y < FLOOR; y++) c[y] = STONE;
        c[FLOOR] = Zone.roll(x, z, 79) < 3 ? B_STAIN : B_FLOOR;
        int mz18 = Math.floorMod(z, 18);
        if (Math.floorMod(x, 4) == 0 && mz18 >= 2 && mz18 <= 6) c[FLOOR] = B_LINE; // разметка

        int mx = Math.floorMod(x, 9), mz = Math.floorMod(z, 9);
        boolean pillar = mx <= 1 && mz <= 1;
        int ox = Math.floorMod(x, 20), oz = Math.floorMod(z, 20);
        boolean wallZ = Math.floorMod(z, 54) == 0 && !(ox >= 8 && ox <= 11);
        boolean wallX = Math.floorMod(x, 72) == 0 && !(oz >= 8 && oz <= 11);
        if (pillar || wallZ || wallX) {
            for (int y = 65; y <= 69; y++) c[y] = B_PILLAR;
            if (pillar) c[65] = B_STRIPE;
        }
        boolean light = mx == 5 && mz == 5 && Zone.roll(Math.floorDiv(x, 9), Math.floorDiv(z, 9), 81) < 45;
        c[70] = light ? B_LIGHT : B_CEIL;
        for (int y = 71; y <= 75; y++) c[y] = STONE;
    }
}
