package com.theunknown.events;

import com.theunknown.TUData;
import com.mojang.brigadier.CommandDispatcher;
import com.mojang.brigadier.arguments.FloatArgumentType;
import com.mojang.brigadier.builder.LiteralArgumentBuilder;
import com.theunknown.TUConfig;
import com.theunknown.TheUnknown;
import com.theunknown.entity.WatcherEntity;
import com.theunknown.horror.FearManager;
import com.theunknown.horror.HauntDirector;
import com.theunknown.horror.Scheduler;
import com.theunknown.horror.SoundUtil;
import com.theunknown.network.ClientEffectPacket;
import com.theunknown.network.TUNetwork;
import com.theunknown.registry.ModSounds;
import com.theunknown.world.EmptyManager;
import com.theunknown.world.ModDimensions;
import com.theunknown.world.SinkholeManager;
import com.theunknown.world.gen.Zone;
import net.minecraft.commands.CommandSourceStack;
import net.minecraft.commands.Commands;
import net.minecraft.network.chat.Component;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.util.RandomSource;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.MobCategory;
import net.minecraft.world.entity.MobSpawnType;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.ServerLevelAccessor;
import net.minecraftforge.event.RegisterCommandsEvent;
import net.minecraftforge.event.TickEvent;
import net.minecraftforge.event.entity.living.MobSpawnEvent;
import net.minecraftforge.event.entity.player.PlayerEvent;
import net.minecraftforge.event.entity.player.PlayerSleepInBedEvent;
import net.minecraftforge.event.entity.player.PlayerWakeUpEvent;
import net.minecraftforge.event.server.ServerStoppingEvent;
import net.minecraftforge.eventbus.api.Event;
import net.minecraftforge.eventbus.api.SubscribeEvent;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.registries.ForgeRegistries;

@Mod.EventBusSubscriber(modid = TheUnknown.MODID, bus = Mod.EventBusSubscriber.Bus.FORGE)
public final class CommonEvents {
    private static final RandomSource R = RandomSource.create();

    private CommonEvents() {}

    // ---------------------------------------------------------------- тики

    @SubscribeEvent
    public static void onPlayerTick(TickEvent.PlayerTickEvent e) {
        if (e.phase != TickEvent.Phase.END || !(e.player instanceof ServerPlayer p)) return;
        if (p.tickCount % 20 != 0) return;
        EmptyManager.tickPlayer(p);
        if (!EmptyManager.isInEmpty(p)) SinkholeManager.tickPlayer(p);
        FearManager.tickPlayer(p);
        HauntDirector.tickPlayer(p);
    }

    @SubscribeEvent
    public static void onServerTick(TickEvent.ServerTickEvent e) {
        if (e.phase != TickEvent.Phase.END) return;
        SinkholeManager.tickServer();
        Scheduler.tick();
    }

    @SubscribeEvent
    public static void onServerStopping(ServerStoppingEvent e) {
        SinkholeManager.closeAll();
        Scheduler.stop();
    }

    @SubscribeEvent
    public static void onLogin(PlayerEvent.PlayerLoggedInEvent e) {
        if (e.getEntity() instanceof ServerPlayer p) FearManager.sync(p, true);
    }

    @SubscribeEvent
    public static void onDimensionChange(PlayerEvent.PlayerChangedDimensionEvent e) {
        if (e.getEntity() instanceof ServerPlayer p) FearManager.sync(p, true);
    }

    // ---------------------------------------------------------------- сон

    @SubscribeEvent
    public static void onSleep(PlayerSleepInBedEvent e) {
        Player p = e.getEntity();
        if (p.level().dimension() == ModDimensions.THE_EMPTY) {
            e.setResult(Player.BedSleepingProblem.OTHER_PROBLEM);
            p.displayClientMessage(Component.translatable("message.the_unknown.no_sleep_empty"), true);
            return;
        }
        int r = TUConfig.SLEEP_BLOCK_RADIUS.get();
        if (r > 0 && !p.level().getEntitiesOfClass(WatcherEntity.class, p.getBoundingBox().inflate(r)).isEmpty()) {
            e.setResult(Player.BedSleepingProblem.OTHER_PROBLEM);
            p.displayClientMessage(Component.translatable("message.the_unknown.no_sleep_watched"), true);
        }
    }

    /** Редкие странности после пробуждения. */
    @SubscribeEvent
    public static void onWakeUp(PlayerWakeUpEvent e) {
        if (!(e.getEntity() instanceof ServerPlayer p) || R.nextFloat() > 0.25F) return;
        Scheduler.schedule(40 + R.nextInt(60), () -> {
            if (p.hasDisconnected()) return;
            switch (R.nextInt(4)) {
                case 0 -> {
                    if (!HauntDirector.window(p)) HauntDirector.run(p, HauntDirector.Event.FOOTSTEPS);
                }
                case 1 -> p.sendSystemMessage(Component.literal("<???> ")
                        .append(Component.translatable("message.the_unknown.wake")));
                case 2 -> HauntDirector.run(p, HauntDirector.Event.DOORS);
                default -> SoundUtil.playNear(p, ModSounds.KNOCK.get(), 1.0F, 0.9F);
            }
            FearManager.add(p, 8.0F);
        });
    }

    // ---------------------------------------------------------------- мобы

    /** Естественный спавн и спавн при генерации чанков. */
    @SubscribeEvent
    public static void onSpawnPlacement(MobSpawnEvent.SpawnPlacementCheck e) {
        if (!isOverworld(e.getLevel())) return;
        if (shouldBlock(e.getEntityType(), e.getSpawnType())) e.setResult(Event.Result.DENY);
    }

    /** Патрули, осады, структуры, спавнеры и прочее. */
    @SubscribeEvent
    public static void onFinalizeSpawn(MobSpawnEvent.FinalizeSpawn e) {
        if (!isOverworld(e.getLevel())) return;
        if (shouldBlock(e.getEntity().getType(), e.getSpawnType())) e.setSpawnCancelled(true);
    }

    private static boolean isOverworld(ServerLevelAccessor level) {
        return level.getLevel().dimension() == Level.OVERWORLD;
    }

    private static boolean shouldBlock(EntityType<?> type, MobSpawnType spawnType) {
        if (!isAutomatic(spawnType)) return false; // яйца, команды, ведро — разрешены
        ResourceLocation id = ForgeRegistries.ENTITY_TYPES.getKey(type);
        if (id != null && id.getNamespace().equals(TheUnknown.MODID)) return false;
        MobCategory cat = type.getCategory();
        if (TUConfig.DISABLE_HOSTILES.get() && cat == MobCategory.MONSTER) return true;
        if (TUConfig.FILTER_ANIMALS.get() && (cat == MobCategory.CREATURE || cat == MobCategory.AMBIENT)) {
            return id == null || !TUConfig.ALLOWED_ANIMALS.get().contains(id.toString());
        }
        return false;
    }

    private static boolean isAutomatic(MobSpawnType t) {
        return switch (t) {
            case NATURAL, CHUNK_GENERATION, SPAWNER, STRUCTURE, PATROL, EVENT, REINFORCEMENT, JOCKEY -> true;
            default -> false;
        };
    }

    // ---------------------------------------------------------------- команды (для тестов)

    @SubscribeEvent
    public static void onRegisterCommands(RegisterCommandsEvent e) {
        CommandDispatcher<CommandSourceStack> d = e.getDispatcher();

        LiteralArgumentBuilder<CommandSourceStack> event = Commands.literal("event");
        for (HauntDirector.Event ev : HauntDirector.Event.values()) {
            event.then(Commands.literal(ev.name().toLowerCase()).executes(ctx -> {
                HauntDirector.run(ctx.getSource().getPlayerOrException(), ev);
                return 1;
            }));
        }
        LiteralArgumentBuilder<CommandSourceStack> spawn = Commands.literal("spawn");
        for (HauntDirector.Creature c : HauntDirector.Creature.values()) {
            spawn.then(Commands.literal(c.name().toLowerCase()).executes(ctx -> {
                if (!HauntDirector.spawnCreature(ctx.getSource().getPlayerOrException(), c)) {
                    ctx.getSource().sendFailure(Component.translatable("command.the_unknown.no_space"));
                    return 0;
                }
                return 1;
            }));
        }

        d.register(Commands.literal("theunknown").requires(s -> s.hasPermission(2))
                .then(Commands.literal("sinkhole").executes(ctx -> {
                    if (!SinkholeManager.openUnderPlayer(ctx.getSource().getPlayerOrException())) {
                        ctx.getSource().sendFailure(Component.translatable("command.the_unknown.no_space"));
                        return 0;
                    }
                    return 1;
                }))
                .then(Commands.literal("nearby").executes(ctx -> {
                    if (!SinkholeManager.openNearby(ctx.getSource().getPlayerOrException())) {
                        ctx.getSource().sendFailure(Component.translatable("command.the_unknown.no_space"));
                        return 0;
                    }
                    return 1;
                }))
                .then(Commands.literal("empty").executes(ctx -> {
                    EmptyManager.sendToEmpty(ctx.getSource().getPlayerOrException());
                    return 1;
                }))
                .then(Commands.literal("return").executes(ctx -> {
                    EmptyManager.returnToOverworld(ctx.getSource().getPlayerOrException());
                    return 1;
                }))
                .then(Commands.literal("jumpscare").executes(ctx -> {
                    TUNetwork.send(ctx.getSource().getPlayerOrException(), ClientEffectPacket.JUMPSCARE, 16);
                    return 1;
                }))
                .then(Commands.literal("fear")
                        .executes(ctx -> {
                            ServerPlayer p = ctx.getSource().getPlayerOrException();
                            ctx.getSource().sendSuccess(() -> Component.literal("Fear: " + Math.round(FearManager.get(p))), false);
                            return 1;
                        })
                        .then(Commands.argument("value", FloatArgumentType.floatArg(0, 100)).executes(ctx -> {
                            ServerPlayer p = ctx.getSource().getPlayerOrException();
                            FearManager.set(p, FloatArgumentType.getFloat(ctx, "value"));
                            FearManager.sync(p, true);
                            return 1;
                        })))
                .then(event)
                .then(spawn)
                .then(Commands.literal("info").executes(ctx -> {
                    ServerPlayer p = ctx.getSource().getPlayerOrException();
                    long left = TUData.of(p).contains(EmptyManager.KEY_RETURN_AT)
                            ? (TUData.of(p).getLong(EmptyManager.KEY_RETURN_AT) - EmptyManager.now(p.server)) / 20
                            : -1;
                    String zone = EmptyManager.isInEmpty(p) ? Zone.at(p.getBlockX(), p.getBlockZ()).name() : "-";
                    ctx.getSource().sendSuccess(() -> Component.translatable("command.the_unknown.info",
                            p.level().dimension().location().toString(), zone, String.valueOf(left),
                            String.valueOf(Math.round(FearManager.get(p)))), false);
                    return 1;
                })));
    }
}
