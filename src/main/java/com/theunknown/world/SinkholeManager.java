package com.theunknown.world;

import com.theunknown.TUData;
import com.theunknown.TUConfig;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.util.RandomSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.Entity;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.levelgen.Heightmap;
import net.minecraft.world.phys.AABB;

import javax.annotation.Nullable;
import java.util.*;

/**
 * Случайные провалы: земля исчезает, игрок падает, экран темнеет,
 * игрок попадает в THE EMPTY, провал закрывается.
 */
public final class SinkholeManager {
    /** Без обновления соседей, без выпадения предметов — чтобы ничего не ломалось и не дюпалось. */
    private static final int FLAGS = Block.UPDATE_CLIENTS | Block.UPDATE_KNOWN_SHAPE | Block.UPDATE_SUPPRESS_DROPS;
    private static final List<Sinkhole> ACTIVE = new ArrayList<>();
    private static final RandomSource RANDOM = RandomSource.create();

    private SinkholeManager() {}

    // ---------------------------------------------------------------- триггер

    /** Раз в секунду для каждого игрока в обычном мире. */
    public static void tickPlayer(ServerPlayer p) {
        if (!TUConfig.SINKHOLES_ENABLED.get() || !canTrigger(p)) return;
        long now = EmptyManager.now(p.server);
        if (now < TUData.of(p).getLong(EmptyManager.KEY_COOLDOWN)) return;

        double under = TUConfig.UNDER_PLAYER_AVG_MINUTES.get();
        if (under > 0 && RANDOM.nextDouble() < 1.0 / (under * 60.0)) {
            if (openUnderPlayer(p)) return;
        }
        double near = TUConfig.NEARBY_AVG_MINUTES.get();
        if (near > 0 && RANDOM.nextDouble() < 1.0 / (near * 60.0)) {
            openNearby(p);
        }
    }

    private static boolean canTrigger(ServerPlayer p) {
        return p.level().dimension() == Level.OVERWORLD
                && !p.isCreative() && !p.isSpectator()
                && p.onGround() && !p.isPassenger() && !p.isFallFlying()
                && !p.isInWaterOrBubble() && !p.isSleeping() && !p.getAbilities().flying;
    }

    // ---------------------------------------------------------------- открытие

    public static boolean openUnderPlayer(ServerPlayer p) {
        ServerLevel level = p.serverLevel();
        BlockPos top = BlockPos.containing(p.getX(), p.getY() - 0.5, p.getZ());
        Sinkhole s = tryOpen(level, top, 1, TUConfig.SINKHOLE_DEPTH.get(), 200);
        if (s == null) return false;
        level.playSound(null, top, SoundEvents.GRAVEL_BREAK, SoundSource.BLOCKS, 1.0F, 0.4F);
        setCooldown(p);
        return true;
    }

    public static boolean openNearby(ServerPlayer p) {
        ServerLevel level = p.serverLevel();
        for (int attempt = 0; attempt < 8; attempt++) {
            double angle = RANDOM.nextDouble() * Math.PI * 2;
            double dist = 4 + RANDOM.nextDouble() * 7;
            int x = (int) Math.floor(p.getX() + Math.cos(angle) * dist);
            int z = (int) Math.floor(p.getZ() + Math.sin(angle) * dist);
            int y = level.getHeight(Heightmap.Types.MOTION_BLOCKING_NO_LEAVES, x, z) - 1;
            if (Math.abs(y - p.getBlockY()) > 4) continue;
            int radius = RANDOM.nextInt(2) + 1;
            int lifetime = 160 + RANDOM.nextInt(240);
            Sinkhole s = tryOpen(level, new BlockPos(x, y, z), radius, TUConfig.SINKHOLE_DEPTH.get(), lifetime);
            if (s != null) {
                level.playSound(null, s.center(), SoundEvents.GRAVEL_BREAK, SoundSource.BLOCKS, 0.5F, 0.3F);
                setCooldown(p);
                return true;
            }
        }
        return false;
    }

    private static void setCooldown(ServerPlayer p) {
        long cd = EmptyManager.now(p.server) + TUConfig.SINKHOLE_COOLDOWN_MINUTES.get() * 1200L;
        TUData.of(p).putLong(EmptyManager.KEY_COOLDOWN, cd);
    }

    @Nullable
    private static Sinkhole tryOpen(ServerLevel level, BlockPos top, int radius, int depth, int lifetime) {
        int bottomY = Math.max(level.getMinBuildHeight() + 2, top.getY() - depth + 1);
        if (top.getY() - bottomY < 3) return null;

        for (Sinkhole other : ACTIVE) {
            if (other.level == level && other.center().distSqr(top) < 100) return null;
        }

        // Проверка: вокруг нет жидкостей (иначе вода зальёт провал).
        for (int dx = -radius - 1; dx <= radius + 1; dx++) {
            for (int dz = -radius - 1; dz <= radius + 1; dz++) {
                for (int y = top.getY() + 1; y >= bottomY; y--) {
                    if (!level.getFluidState(new BlockPos(top.getX() + dx, y, top.getZ() + dz)).isEmpty()) return null;
                }
            }
        }

        LinkedHashMap<BlockPos, BlockState> saved = new LinkedHashMap<>();
        for (int dx = -radius; dx <= radius; dx++) {
            for (int dz = -radius; dz <= radius; dz++) {
                if (dx * dx + dz * dz > radius * radius + radius) continue; // круглая форма

                // Трава, цветы, снег над провалом — убираем вместе с землёй.
                for (int h = 2; h >= 1; h--) {
                    BlockPos pos = new BlockPos(top.getX() + dx, top.getY() + h, top.getZ() + dz);
                    BlockState st = level.getBlockState(pos);
                    if (st.isAir()) continue;
                    if (st.hasBlockEntity() || !st.getCollisionShape(level, pos).isEmpty()) return null;
                    saved.put(pos, st);
                }

                for (int y = top.getY(); y >= bottomY; y--) {
                    BlockPos pos = new BlockPos(top.getX() + dx, y, top.getZ() + dz);
                    BlockState st = level.getBlockState(pos);
                    if (st.hasBlockEntity()) return null;
                    if (st.getDestroySpeed(level, pos) < 0) return null; // бедрок и т.п.
                    if (y == top.getY() && !st.isFaceSturdy(level, pos, Direction.UP)) return null;
                    if (!st.isAir()) saved.put(pos, st);
                }
            }
        }
        if (saved.isEmpty()) return null;

        for (BlockPos pos : saved.keySet()) {
            level.setBlock(pos, Blocks.AIR.defaultBlockState(), FLAGS);
        }
        Sinkhole s = new Sinkhole(level, top.getX(), top.getZ(), radius, top.getY(), bottomY, saved, lifetime);
        ACTIVE.add(s);
        return s;
    }

    // ---------------------------------------------------------------- тик

    public static void tickServer() {
        Iterator<Sinkhole> it = ACTIVE.iterator();
        while (it.hasNext()) {
            Sinkhole s = it.next();
            s.age++;
            for (ServerPlayer p : new ArrayList<>(s.level.players())) {
                if (p.isSpectator() || p.isCreative() || !s.contains(p)) continue;
                if (p.getY() < s.topY + 0.6) {
                    int t = s.fallTicks.merge(p.getUUID(), 1, Integer::sum);
                    if (t == 1) {
                        p.addEffect(new MobEffectInstance(MobEffects.BLINDNESS, 60, 0, false, false));
                    }
                    if (p.getY() < s.topY - 2.5 || t >= 20) {
                        EmptyManager.sendToEmpty(p);
                        s.closeAt = Math.min(s.closeAt, s.age + 20); // закрыть после перемещения
                    }
                }
            }
            if (s.age >= s.closeAt) {
                s.close();
                it.remove();
            }
        }
    }

    /** При остановке сервера закрываем все провалы — в мире не остаётся дыр. */
    public static void closeAll() {
        for (Sinkhole s : ACTIVE) s.close();
        ACTIVE.clear();
    }

    // ---------------------------------------------------------------- данные

    private static final class Sinkhole {
        final ServerLevel level;
        final int cx, cz, radius, topY, bottomY;
        final LinkedHashMap<BlockPos, BlockState> saved;
        final Map<UUID, Integer> fallTicks = new HashMap<>();
        int age;
        int closeAt;

        Sinkhole(ServerLevel level, int cx, int cz, int radius, int topY, int bottomY,
                 LinkedHashMap<BlockPos, BlockState> saved, int lifetime) {
            this.level = level;
            this.cx = cx;
            this.cz = cz;
            this.radius = radius;
            this.topY = topY;
            this.bottomY = bottomY;
            this.saved = saved;
            this.closeAt = lifetime;
        }

        BlockPos center() {
            return new BlockPos(cx, topY, cz);
        }

        AABB box() {
            return new AABB(cx - radius, bottomY - 3, cz - radius, cx + radius + 1, topY + 1, cz + radius + 1);
        }

        boolean contains(Entity e) {
            return box().contains(e.position());
        }

        void close() {
            // Всё, что осталось внутри, выталкиваем наверх, чтобы не замуровать.
            for (Entity e : level.getEntities((Entity) null, box(), ent -> true)) {
                e.teleportTo(e.getX(), topY + 1.1, e.getZ());
                e.resetFallDistance();
            }
            List<Map.Entry<BlockPos, BlockState>> entries = new ArrayList<>(saved.entrySet());
            Collections.reverse(entries); // снизу вверх
            for (Map.Entry<BlockPos, BlockState> en : entries) {
                if (level.getBlockState(en.getKey()).isAir()) {
                    level.setBlock(en.getKey(), en.getValue(), FLAGS);
                }
            }
            level.playSound(null, center(), SoundEvents.ROOTED_DIRT_PLACE, SoundSource.BLOCKS, 0.4F, 0.5F);
        }
    }
}
