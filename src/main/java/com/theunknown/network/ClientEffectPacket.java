package com.theunknown.network;

import net.minecraft.network.FriendlyByteBuf;
import net.minecraftforge.api.distmarker.Dist;
import net.minecraftforge.fml.DistExecutor;
import net.minecraftforge.network.NetworkEvent;

import java.util.function.Supplier;

/** Сервер → клиент: эффекты, которые можно сделать только на клиенте. */
public class ClientEffectPacket {
    public static final byte SILENCE = 0;
    public static final byte JUMPSCARE = 1;
    public static final byte FEAR = 2;
    public static final byte HALLUCINATION = 3;

    public final byte type;
    public final int value;

    public ClientEffectPacket(byte type, int value) {
        this.type = type;
        this.value = value;
    }

    public ClientEffectPacket(FriendlyByteBuf buf) {
        this.type = buf.readByte();
        this.value = buf.readVarInt();
    }

    public void encode(FriendlyByteBuf buf) {
        buf.writeByte(type);
        buf.writeVarInt(value);
    }

    public static void handle(ClientEffectPacket msg, Supplier<NetworkEvent.Context> ctx) {
        DistExecutor.unsafeRunWhenOn(Dist.CLIENT,
                () -> () -> com.theunknown.client.ClientEffects.apply(msg.type, msg.value));
    }
}
