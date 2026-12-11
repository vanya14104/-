package com.theunknown.world;

import com.theunknown.TUData;
import com.theunknown.TUConfig;
import com.theunknown.TheUnknown;
import com.theunknown.horror.FearManager;
import com.theunknown.world.gen.ZoneColumns;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.network.chat.Component;
import net.minecraft.server.MinecraftServer;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.util.RandomSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.levelgen.Heightmap;
import net.minecraft.world.phys.Vec3;

/** Отправка в THE EMPTY, таймер пребывания и возвращение в обычный мир. */
public final class EmptyManager {
    public static final String KEY_RETURN_AT = "tu_return_at";
    public static final String KEY_ORIGIN_X = "tu_origin_x";
    public static final String KEY_ORIGIN_Z = "tu_origin_z";
    public static final String KEY_COOLDOWN = "tu_sinkhole_cooldown";

    private static final RandomSource RANDOM = RandomSource.create();
    private static final int EMPTY_SPREAD = 2000;

    private EmptyManager() {}

    public static boolean isInEmpty(ServerPlayer p) {
        return p.level().dimension() == ModDimensions.THE_EMPTY;
    }

    public static long now(MinecraftServer server) {
        return server.overworld().getGameTime();
    }

    public static void sendToEmpty(ServerPlayer p) {
        ServerLevel empty = p.server.getLevel(ModDimensions.THE_EMPTY);
        if (empty == null) {
            TheUnknown.LOGGER.error("Dimension {} not found. Check data/the_unknown/dimension.", ModDimensions.THE_EMPTY.location());
            return;
        }
        CompoundTag d = TUData.of(p);
        if (!isInEmpty(p)) {
            d.putInt(KEY_ORIGIN_X, p.getBlockX());
            d.putInt(KEY_ORIGIN_Z, p.getBlockZ());
        }
        scheduleReturn(p);

        int x = RANDOM.nextInt(EMPTY_SPREAD * 2 + 1) - EMPTY_SPREAD;
        int z = RANDOM.nextInt(EMPTY_SPREAD * 2 + 1) - EMPTY_SPREAD;
        BlockPos spot = findEmptySpot(empty, x, z);

        teleport(p, empty, Vec3.atBottomCenterOf(spot));
        darken(p, 70);
        FearManager.add(p, 15.0F);
    }

    /**
     * В THE EMPTY есть закрытые зоны (залы, парковки), поэтому карта высот не подходит:
     * ищем пол на уровне земли, где есть два свободных блока.
     */
    private static BlockPos findEmptySpot(ServerLevel level, int x, int z) {
        for (int r = 0; r <= 24; r += 3) {
            for (int i = 0; i < (r == 0 ? 1 : 8); i++) {
                double a = i * Math.PI / 4.0D;
                int px = x + (int) Math.round(Math.cos(a) * r);
                int pz = z + (int) Math.round(Math.sin(a) * r);
                level.getChunk(px >> 4, pz >> 4);
                // Только уровень пола: иначе игрок мог оказаться на крыше залов, парковки или на дереве.
                BlockPos pos = new BlockPos(px, ZoneColumns.FLOOR + 1, pz);
                if (level.getBlockState(pos.below()).isFaceSturdy(level, pos.below(), Direction.UP)
                        && level.getBlockState(pos).getCollisionShape(level, pos).isEmpty()
                        && level.getBlockState(pos.above()).getCollisionShape(level, pos.above()).isEmpty()) {
                    return pos;
                }
            }
        }
        BlockPos fallback = new BlockPos(x, ZoneColumns.FLOOR + 1, z);
        level.setBlock(fallback, Blocks.AIR.defaultBlockState(), 3);
        level.setBlock(fallback.above(), Blocks.AIR.defaultBlockState(), 3);
        return fallback;
    }

    public static void scheduleReturn(ServerPlayer p) {
        int min = TUConfig.MIN_STAY_MINUTES.get();
        int max = Math.max(min, TUConfig.MAX_STAY_MINUTES.get());
        long stayTicks = min * 1200L + RANDOM.nextInt((max - min) * 1200 + 1);
        TUData.of(p).putLong(KEY_RETURN_AT, now(p.server) + stayTicks);
    }

    public static void returnToOverworld(ServerPlayer p) {
        ServerLevel ow = p.server.overworld();
        CompoundTag d = TUData.of(p);
        BlockPos spawn = ow.getSharedSpawnPos();
        int ox = d.contains(KEY_ORIGIN_X) ? d.getInt(KEY_ORIGIN_X) : spawn.getX();
        int oz = d.contains(KEY_ORIGIN_Z) ? d.getInt(KEY_ORIGIN_Z) : spawn.getZ();

        BlockPos target = null;
        int minD = TUConfig.RETURN_MIN_DISTANCE.get();
        int maxD = Math.max(minD, TUConfig.RETURN_MAX_DISTANCE.get());
        for (int attempt = 0; attempt < 16 && target == null; attempt++) {
            double angle = RANDOM.nextDouble() * Math.PI * 2;
            int dist = minD + RANDOM.nextInt(maxD - minD + 1);
            int x = ox + (int) (Math.cos(angle) * dist);
            int z = oz + (int) (Math.sin(angle) * dist);
            target = safeSurface(ow, x, z);
        }
        if (target == null) {
            ow.getChunk(spawn.getX() >> 4, spawn.getZ() >> 4);
            target = new BlockPos(spawn.getX(),
                    ow.getHeight(Heightmap.Types.MOTION_BLOCKING_NO_LEAVES, spawn.getX(), spawn.getZ()), spawn.getZ());
        }

        d.remove(KEY_RETURN_AT);
        d.putLong(KEY_COOLDOWN, now(p.server) + TUConfig.SINKHOLE_COOLDOWN_MINUTES.get() * 1200L);

        teleport(p, ow, Vec3.atBottomCenterOf(target));
        darken(p, 50);
        p.displayClientMessage(Component.translatable("message.the_unknown.return"), true);
    }

    /** Вызывается раз в секунду для каждого игрока. */
    public static void tickPlayer(ServerPlayer p) {
        CompoundTag d = TUData.of(p);
        if (isInEmpty(p)) {
            if (!d.contains(KEY_RETURN_AT)) {
                scheduleReturn(p);
            } else if (now(p.server) >= d.getLong(KEY_RETURN_AT)) {
                returnToOverworld(p);
            }
        } else if (d.contains(KEY_RETURN_AT)) {
            // Игрок покинул THE EMPTY иначе (смерть, команда) — сбрасываем таймер.
            d.remove(KEY_RETURN_AT);
        }
    }

    private static BlockPos safeSurface(ServerLevel level, int x, int z) {
        level.getChunk(x >> 4, z >> 4);
        int y = level.getHeight(Heightmap.Types.MOTION_BLOCKING_NO_LEAVES, x, z);
        BlockPos below = new BlockPos(x, y - 1, z);
        BlockState st = level.getBlockState(below);
        if (y <= level.getMinBuildHeight() + 1) return null;
        if (!st.getFluidState().isEmpty()) return null;
        if (!st.isFaceSturdy(level, below, Direction.UP)) return null;
        return new BlockPos(x, y, z);
    }

    private static void teleport(ServerPlayer p, ServerLevel dest, Vec3 pos) {
        p.stopRiding();
        p.resetFallDistance();
        if (p.level() == dest) {
            p.teleportTo(pos.x, pos.y, pos.z);
        } else {
            p.changeDimension(dest, new SilentTeleporter(pos));
        }
        p.resetFallDistance();
    }

    private static void darken(ServerPlayer p, int ticks) {
        p.removeEffect(MobEffects.BLINDNESS);
        p.addEffect(new MobEffectInstance(MobEffects.BLINDNESS, ticks, 0, false, false));
    }
}
