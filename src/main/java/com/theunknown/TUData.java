package com.theunknown;

import net.minecraft.nbt.CompoundTag;
import net.minecraft.nbt.Tag;
import net.minecraft.server.level.ServerPlayer;

/**
 * Данные мода на игроке. Хранятся в разделе "PlayerPersisted", который Forge переносит
 * на нового игрока после смерти — иначе страх, пауза между провалами и точка возвращения
 * сбрасывались бы при каждой смерти.
 */
public final class TUData {
    private static final String PERSISTED = "PlayerPersisted";
    private static final String ROOT = "the_unknown";

    private TUData() {}

    public static CompoundTag of(ServerPlayer p) {
        CompoundTag forge = p.getPersistentData();
        if (!forge.contains(PERSISTED, Tag.TAG_COMPOUND)) forge.put(PERSISTED, new CompoundTag());
        CompoundTag persisted = forge.getCompound(PERSISTED);
        if (!persisted.contains(ROOT, Tag.TAG_COMPOUND)) persisted.put(ROOT, new CompoundTag());
        return persisted.getCompound(ROOT);
    }
}
