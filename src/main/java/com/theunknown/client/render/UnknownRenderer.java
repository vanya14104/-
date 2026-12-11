package com.theunknown.client.render;

import com.mojang.blaze3d.vertex.PoseStack;
import com.theunknown.TheUnknown;
import com.theunknown.entity.UnknownEntity;
import net.minecraft.client.model.PlayerModel;
import net.minecraft.client.model.geom.ModelLayers;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.entity.HumanoidMobRenderer;
import net.minecraft.resources.ResourceLocation;

/** Высокая вытянутая чёрная фигура без лица. */
public class UnknownRenderer extends HumanoidMobRenderer<UnknownEntity, PlayerModel<UnknownEntity>> {
    private static final ResourceLocation TEXTURE = new ResourceLocation(TheUnknown.MODID, "textures/entity/the_unknown.png");

    public UnknownRenderer(EntityRendererProvider.Context ctx) {
        super(ctx, new PlayerModel<>(ctx.bakeLayer(ModelLayers.PLAYER_SLIM), true), 0.0F);
    }

    @Override
    protected void scale(UnknownEntity entity, PoseStack pose, float partialTick) {
        pose.scale(0.8F, 1.75F, 0.8F);
    }

    @Override
    public ResourceLocation getTextureLocation(UnknownEntity entity) {
        return TEXTURE;
    }
}
