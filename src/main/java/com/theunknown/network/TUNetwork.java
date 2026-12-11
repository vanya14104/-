package com.theunknown.network;

import com.theunknown.TheUnknown;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.server.level.ServerPlayer;
import net.minecraftforge.network.NetworkDirection;
import net.minecraftforge.network.NetworkRegistry;
import net.minecraftforge.network.PacketDistributor;
import net.minecraftforge.network.simple.SimpleChannel;

public final class TUNetwork {
    private static final String VERSION = "1";
    public static final SimpleChannel CHANNEL = NetworkRegistry.newSimpleChannel(
            new ResourceLocation(TheUnknown.MODID, "main"), () -> VERSION, VERSION::equals, VERSION::equals);

    private static boolean registered;

    private TUNetwork() {}

    public static void register() {
        if (registered) return;
        registered = true;
        CHANNEL.messageBuilder(ClientEffectPacket.class, 0, NetworkDirection.PLAY_TO_CLIENT)
                .encoder(ClientEffectPacket::encode)
                .decoder(ClientEffectPacket::new)
                .consumerMainThread(ClientEffectPacket::handle)
                .add();
    }

    public static void send(ServerPlayer p, byte type, int value) {
        if (p.connection == null) return;
        CHANNEL.send(PacketDistributor.PLAYER.with(() -> p), new ClientEffectPacket(type, value));
    }
}
