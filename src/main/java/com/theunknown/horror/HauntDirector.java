package com.theunknown.horror;

import com.theunknown.TUConfig;
import com.theunknown.entity.HerobrineEntity;
import com.theunknown.entity.UnknownEntity;
import com.theunknown.entity.WatcherEntity;
import com.theunknown.network.ClientEffectPacket;
import com.theunknown.network.TUNetwork;
import com.theunknown.registry.ModEntities;
import com.theunknown.registry.ModSounds;
import com.theunknown.world.EmptyManager;
import net.minecraft.ChatFormatting;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.network.chat.Component;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvent;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.util.Mth;
import net.minecraft.util.RandomSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.DoorBlock;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.block.state.properties.DoubleBlockHalf;
import net.minecraft.world.phys.Vec3;
import net.minecraftforge.common.Tags;

import javax.annotation.Nullable;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/** Режиссёр ужаса: решает, когда и что случится с игроком. */
public final class HauntDirector {
    public enum Event { FOOTSTEPS, DISTANT_SOUND, SILENCE, CHAT, JOIN_LEAVE, TRACKS, DOORS, HALLUCINATION, WINDOW, BREATH }
    public enum Creature { HEROBRINE, HEADLESS_STEVE, THE_UNKNOWN }

    private static final RandomSource R = RandomSource.create();
    private static final int TRACK_FLAGS = Block.UPDATE_CLIENTS | Block.UPDATE_KNOWN_SHAPE;

    private static final String[] WHISPERS = {
            "ты слышишь?", "я рядом", "не оборачивайся", "он смотрит", "почему ты здесь",
            "проснись", "...", "здесь никого нет", "тебя ищут", "ты не один", "дверь открыта",
            "не спи", "я видел тебя", "вернись"
    };

    private HauntDirector() {}

    /** Раз в секунду для каждого игрока. */
    public static void tickPlayer(ServerPlayer p) {
        if (p.isSpectator() || p.isCreative()) return;
        float fear = FearManager.get(p);
        boolean empty = EmptyManager.isInEmpty(p);
        double mult = (1.0D + fear / 40.0D) * (empty ? 2.5D : 1.0D);

        if (TUConfig.EVENTS_ENABLED.get()) {
            double avg = TUConfig.EVENTS_AVG_MINUTES.get();
            if (avg > 0 && R.nextDouble() < mult / (avg * 60.0D)) runRandomEvent(p);
        }
        if (TUConfig.CREATURES_ENABLED.get()) {
            double avg = empty ? TUConfig.CREATURES_AVG_MINUTES_EMPTY.get() : TUConfig.CREATURES_AVG_MINUTES_OVERWORLD.get();
            double cm = mult;
            if (!empty && p.level().isDay()) cm *= 0.3D;
            if (avg > 0 && R.nextDouble() < cm / (avg * 60.0D)) spawnCreature(p, null);
        }
    }

    // ---------------------------------------------------------------- события

    public static void runRandomEvent(ServerPlayer p) {
        float fear = FearManager.get(p);
        int roll = R.nextInt(100);
        Event e;
        if (roll < 20) e = Event.FOOTSTEPS;
        else if (roll < 38) e = Event.DISTANT_SOUND;
        else if (roll < 45) e = Event.SILENCE;
        else if (roll < 52) e = Event.CHAT;
        else if (roll < 56) e = Event.JOIN_LEAVE;
        else if (roll < 66) e = Event.TRACKS;
        else if (roll < 77) e = Event.DOORS;
        else if (roll < 84) e = fear > 30 ? Event.HALLUCINATION : Event.BREATH;
        else if (roll < 92) e = Event.WINDOW;
        else e = Event.BREATH;
        run(p, e);
    }

    /** Возвращает true, если событие удалось (для команды). */
    public static boolean run(ServerPlayer p, Event e) {
        int intensity = 1 + R.nextInt(3); // случайная сложность события
        boolean ok = switch (e) {
            case FOOTSTEPS -> footsteps(p, intensity);
            case DISTANT_SOUND -> distantSound(p);
            case SILENCE -> silence(p, intensity);
            case CHAT -> chat(p);
            case JOIN_LEAVE -> joinLeave(p);
            case TRACKS -> tracks(p, intensity);
            case DOORS -> doors(p);
            case HALLUCINATION -> hallucination(p, intensity);
            case WINDOW -> window(p);
            case BREATH -> breath(p);
        };
        if (!ok && e != Event.DISTANT_SOUND) ok = distantSound(p);
        if (ok) FearManager.add(p, 2.0F + intensity);
        return ok;
    }

    private static boolean alive(ServerPlayer p) {
        return !p.hasDisconnected() && p.isAlive();
    }

    private static boolean footsteps(ServerPlayer p, int intensity) {
        Vec3 back = SoundUtil.behind(p, 1.0D).subtract(p.position()).normalize();
        BlockState under = p.level().getBlockState(p.getOnPos());
        SoundEvent step = under.isAir() ? SoundEvents.STONE_STEP : under.getSoundType().getStepSound();
        int steps = 3 + intensity * 2;
        double start = 5.0D + intensity * 2.0D;
        for (int i = 0; i < steps; i++) {
            final int k = i;
            Scheduler.schedule(i * 8, () -> {
                if (!alive(p)) return;
                double d = Math.max(1.5D, start - k * 0.9D);
                Vec3 at = p.position().add(back.scale(d));
                SoundUtil.playAt(p, step, at.x, p.getY(), at.z, 0.7F, 0.85F + R.nextFloat() * 0.1F);
            });
        }
        return true;
    }

    private static boolean distantSound(ServerPlayer p) {
        double a = R.nextDouble() * Math.PI * 2.0D;
        double d = 14.0D + R.nextDouble() * 16.0D;
        double x = p.getX() + Math.cos(a) * d, z = p.getZ() + Math.sin(a) * d, y = p.getY() + R.nextInt(5) - 2;
        switch (R.nextInt(7)) {
            case 0 -> SoundUtil.playAt(p, ModSounds.KNOCK.get(), x, y, z, 1.0F, 0.9F);
            case 1 -> SoundUtil.playAt(p, ModSounds.WHISPER.get(), x, y, z, 0.8F, 0.9F);
            case 2 -> SoundUtil.playAt(p, SoundEvents.AMBIENT_CAVE, x, y, z, 1.0F, 0.8F);
            case 3 -> SoundUtil.playAt(p, SoundEvents.WOODEN_DOOR_CLOSE, x, y, z, 1.0F, 0.7F);
            case 4 -> SoundUtil.playAt(p, SoundEvents.ZOMBIE_ATTACK_WOODEN_DOOR, x, y, z, 0.6F, 0.6F);
            case 5 -> SoundUtil.playAt(p, SoundEvents.GLASS_BREAK, x, y, z, 0.7F, 0.6F);
            default -> SoundUtil.playAt(p, ModSounds.STATIC.get(), x, y, z, 0.5F, 0.7F);
        }
        return true;
    }

    private static boolean silence(ServerPlayer p, int intensity) {
        int duration = 160 + intensity * 120;
        TUNetwork.send(p, ClientEffectPacket.SILENCE, duration);
        Scheduler.schedule(duration + 10, () -> {
            if (alive(p)) SoundUtil.playNear(p, R.nextBoolean() ? ModSounds.BREATH.get() : ModSounds.KNOCK.get(), 1.0F, 0.8F);
        });
        return true;
    }

    private static boolean chat(ServerPlayer p) {
        String[] names = {"???", "Herobrine", "null", p.getGameProfile().getName()};
        String name = names[R.nextInt(names.length)];
        String msg = WHISPERS[R.nextInt(WHISPERS.length)];
        p.sendSystemMessage(Component.literal("<" + name + "> " + msg));
        return true;
    }

    private static boolean joinLeave(ServerPlayer p) {
        p.sendSystemMessage(Component.translatable("multiplayer.player.joined", "Herobrine").withStyle(ChatFormatting.YELLOW));
        Scheduler.schedule(60 + R.nextInt(200), () -> {
            if (alive(p)) p.sendSystemMessage(Component.translatable("multiplayer.player.left", "Herobrine")
                    .withStyle(ChatFormatting.YELLOW));
        });
        return true;
    }

    /** Цепочка тёмных следов, ведущая к игроку. Исчезает через несколько минут. */
    private static boolean tracks(ServerPlayer p, int intensity) {
        ServerLevel level = p.serverLevel();
        double a = R.nextDouble() * Math.PI * 2.0D;
        Vec3 dir = new Vec3(Math.cos(a), 0.0D, Math.sin(a));
        Vec3 perp = new Vec3(-dir.z, 0.0D, dir.x);
        Map<BlockPos, BlockState> changed = new LinkedHashMap<>();
        int len = 8 + intensity * 4;
        for (int i = 0; i < len; i++) {
            Vec3 at = p.position().add(dir.scale(2.5D + i * 1.4D)).add(perp.scale(i % 2 == 0 ? 0.4D : -0.4D));
            BlockPos top = surfaceAt(level, Mth.floor(at.x), Mth.floor(at.z), p.getBlockY());
            if (top == null || changed.containsKey(top)) continue;
            BlockState st = level.getBlockState(top);
            BlockState rep = trackFor(st);
            if (rep == null) continue;
            changed.put(top, st);
            level.setBlock(top, rep, TRACK_FLAGS);
        }
        if (changed.isEmpty()) return false;
        Scheduler.schedule(20 * 60 * (3 + R.nextInt(4)), () -> {
            for (Map.Entry<BlockPos, BlockState> en : changed.entrySet()) {
                BlockState now = level.getBlockState(en.getKey());
                if (now.is(Blocks.SOUL_SOIL) || now.is(Blocks.SOUL_SAND)) level.setBlock(en.getKey(), en.getValue(), TRACK_FLAGS);
            }
        }, true);
        return true;
    }

    @Nullable
    private static BlockState trackFor(BlockState st) {
        if (st.is(Blocks.GRASS_BLOCK) || st.is(Blocks.DIRT) || st.is(Blocks.PODZOL) || st.is(Blocks.COARSE_DIRT)
                || st.is(Blocks.MYCELIUM) || st.is(Blocks.ROOTED_DIRT)) return Blocks.SOUL_SOIL.defaultBlockState();
        if (st.is(Blocks.SAND) || st.is(Blocks.RED_SAND)) return Blocks.SOUL_SAND.defaultBlockState();
        return null;
    }

    @Nullable
    private static BlockPos surfaceAt(ServerLevel level, int x, int z, int aroundY) {
        if (!level.hasChunkAt(new BlockPos(x, aroundY, z))) return null;
        for (int y = aroundY + 3; y >= aroundY - 5; y--) {
            BlockPos pos = new BlockPos(x, y, z);
            BlockState st = level.getBlockState(pos);
            if (st.isAir() || !st.isFaceSturdy(level, pos, Direction.UP)) continue;
            BlockState above = level.getBlockState(pos.above());
            if (above.isAir() || above.canBeReplaced()) return pos;
        }
        return null;
    }

    /** Дверь рядом открывается (и закрывается) сама. */
    private static boolean doors(ServerPlayer p) {
        ServerLevel level = p.serverLevel();
        List<BlockPos> found = new ArrayList<>();
        BlockPos c = p.blockPosition();
        for (BlockPos pos : BlockPos.betweenClosed(c.offset(-12, -4, -12), c.offset(12, 4, 12))) {
            BlockState st = level.getBlockState(pos);
            if (st.getBlock() instanceof DoorBlock && st.getValue(DoorBlock.HALF) == DoubleBlockHalf.LOWER
                    && pos.distSqr(c) > 9) {
                found.add(pos.immutable());
            }
        }
        if (found.isEmpty()) return false;
        BlockPos pos = found.get(R.nextInt(found.size()));
        toggleDoor(level, pos);
        if (R.nextBoolean()) Scheduler.schedule(40 + R.nextInt(80), () -> toggleDoor(level, pos));
        return true;
    }

    private static void toggleDoor(ServerLevel level, BlockPos pos) {
        BlockState st = level.getBlockState(pos);
        if (st.getBlock() instanceof DoorBlock door) {
            door.setOpen(null, level, st, pos, !st.getValue(DoorBlock.OPEN));
        }
    }

    private static boolean hallucination(ServerPlayer p, int intensity) {
        int duration = 100 + intensity * 40;
        p.addEffect(new MobEffectInstance(MobEffects.CONFUSION, duration, 0, false, false));
        TUNetwork.send(p, ClientEffectPacket.HALLUCINATION, duration);
        SoundUtil.playNear(p, ModSounds.WHISPER.get(), 1.0F, 0.7F);
        Vec3 b = SoundUtil.behind(p, 5.0D);
        WatcherEntity ghost = spawnAt(p, ModEntities.THE_UNKNOWN.get(), Mth.floor(b.x), Mth.floor(b.z), false, 80);
        if (ghost instanceof UnknownEntity u) u.setHarmless(); // галлюцинация не пугает скримером, просто исчезает
        return true;
    }

    private static boolean breath(ServerPlayer p) {
        SoundUtil.playNear(p, ModSounds.BREATH.get(), 0.9F, 0.75F + R.nextFloat() * 0.2F);
        return true;
    }

    /** Силуэт в окне: ищет стекло рядом и ставит существо по ту сторону. */
    public static boolean window(ServerPlayer p) {
        ServerLevel level = p.serverLevel();
        for (int i = 0; i < 300; i++) {
            BlockPos pos = p.blockPosition().offset(R.nextInt(41) - 20, R.nextInt(8) - 2, R.nextInt(41) - 20);
            if (pos.distSqr(p.blockPosition()) < 49 || !level.hasChunkAt(pos)) continue;
            BlockState st = level.getBlockState(pos);
            if (!st.is(Tags.Blocks.GLASS) && !st.is(Tags.Blocks.GLASS_PANES)) continue;
            Vec3 dir = Vec3.atCenterOf(pos).subtract(p.position()).multiply(1.0D, 0.0D, 1.0D).normalize();
            Vec3 in = Vec3.atCenterOf(pos).add(dir.scale(1.4D));
            BlockPos s = WatcherEntity.findStandable(level, Mth.floor(in.x), Mth.floor(in.z), pos.getY(), 2);
            if (s == null || Math.abs(s.getY() - pos.getY()) > 2) continue;
            HerobrineEntity e = ModEntities.HEROBRINE.get().create(level);
            if (e == null) return false;
            e.moveTo(s.getX() + 0.5D, s.getY(), s.getZ() + 0.5D, R.nextFloat() * 360.0F, 0.0F);
            e.configure(p, false, 400);
            e.setVanishDistance(4.0D);
            level.addFreshEntity(e);
            return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- существа

    public static boolean spawnCreature(ServerPlayer p, @Nullable Creature forced) {
        ServerLevel level = p.serverLevel();
        if (forced == null && !level.getEntitiesOfClass(WatcherEntity.class, p.getBoundingBox().inflate(160.0D)).isEmpty()) {
            return false;
        }
        boolean empty = EmptyManager.isInEmpty(p);
        Creature type = forced;
        if (type == null) {
            int r = R.nextInt(100);
            if (empty) type = r < 35 ? Creature.HEROBRINE : r < 65 ? Creature.HEADLESS_STEVE : Creature.THE_UNKNOWN;
            else type = r < 50 ? Creature.HEROBRINE : r < 80 ? Creature.HEADLESS_STEVE : Creature.THE_UNKNOWN;
        }

        double angleOffset, minD, maxD;
        int height;
        EntityType<? extends WatcherEntity> entityType;
        switch (type) {
            case HEROBRINE -> { angleOffset = (R.nextDouble() - 0.5D) * 140.0D; minD = 28; maxD = 48; height = 2; entityType = ModEntities.HEROBRINE.get(); }
            case HEADLESS_STEVE -> { angleOffset = 180.0D + (R.nextDouble() - 0.5D) * 100.0D; minD = 18; maxD = 28; height = 2; entityType = ModEntities.HEADLESS_STEVE.get(); }
            default -> { angleOffset = 180.0D + (R.nextDouble() - 0.5D) * 180.0D; minD = 22; maxD = 34; height = 4; entityType = ModEntities.THE_UNKNOWN.get(); }
        }

        float fear = FearManager.get(p);
        double attack = TUConfig.ATTACK_CHANCE.get() * (1.0D + fear / 50.0D);
        for (int attempt = 0; attempt < 12; attempt++) {
            double yaw = Math.toRadians(p.getYRot() + angleOffset + (R.nextDouble() - 0.5D) * 20.0D);
            double d = minD + R.nextDouble() * (maxD - minD);
            int x = Mth.floor(p.getX() - Math.sin(yaw) * d);
            int z = Mth.floor(p.getZ() + Math.cos(yaw) * d);
            BlockPos s = WatcherEntity.findStandable(level, x, z, p.getBlockY(), height);
            if (s == null) continue;
            return spawnAt(p, entityType, s.getX(), s.getZ(), R.nextDouble() < attack, 20 * (40 + R.nextInt(60))) != null;
        }
        return false;
    }

    @Nullable
    private static WatcherEntity spawnAt(ServerPlayer p, EntityType<? extends WatcherEntity> type, int x, int z,
                                         boolean aggressive, int lifetime) {
        ServerLevel level = p.serverLevel();
        BlockPos s = WatcherEntity.findStandable(level, x, z, p.getBlockY(), type == ModEntities.THE_UNKNOWN.get() ? 4 : 2);
        if (s == null) return null;
        WatcherEntity e = type.create(level);
        if (e == null) return null;
        e.moveTo(s.getX() + 0.5D, s.getY(), s.getZ() + 0.5D, R.nextFloat() * 360.0F, 0.0F);
        e.configure(p, aggressive, lifetime);
        level.addFreshEntity(e);
        return e;
    }
}
