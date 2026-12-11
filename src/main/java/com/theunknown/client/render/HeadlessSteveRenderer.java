package com.theunknown.client.render;

import com.theunknown.entity.HeadlessSteveEntity;
import net.minecraft.client.model.PlayerModel;
import net.minecraft.client.model.geom.ModelLayers;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.entity.HumanoidMobRenderer;
import net.minecraft.client.resources.DefaultPlayerSkin;
import net.minecraft.resources.ResourceLocation;

/** Обычный облик игрока из самой игры, но без головы. */
public class HeadlessSteveRenderer extends HumanoidMobRenderer<HeadlessSteveEntity, PlayerModel<HeadlessSteveEntity>> {

    public HeadlessSteveRenderer(EntityRendererProvider.Context ctx) {
        super(ctx, new PlayerModel<>(ctx.bakeLayer(ModelLayers.PLAYER), false), 0.5F);
        this.model.head.visible = false;
        this.model.hat.visible = false;
    }

    @Override
    public ResourceLocation getTextureLocation(HeadlessSteveEntity entity) {
        return DefaultPlayerSkin.getDefaultSkin();
    }
}
