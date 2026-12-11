package com.theunknown.client.render;

import com.theunknown.TheUnknown;
import com.theunknown.entity.HerobrineEntity;
import net.minecraft.client.model.PlayerModel;
import net.minecraft.client.model.geom.ModelLayers;
import net.minecraft.client.renderer.RenderType;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.entity.HumanoidMobRenderer;
import net.minecraft.client.renderer.entity.layers.EyesLayer;
import net.minecraft.client.resources.DefaultPlayerSkin;
import net.minecraft.resources.ResourceLocation;

/** Обычный облик игрока из самой игры + светящиеся белые глаза. */
public class HerobrineRenderer extends HumanoidMobRenderer<HerobrineEntity, PlayerModel<HerobrineEntity>> {
    private static final RenderType EYES = RenderType.eyes(new ResourceLocation(TheUnknown.MODID, "textures/entity/herobrine_eyes.png"));

    public HerobrineRenderer(EntityRendererProvider.Context ctx) {
        super(ctx, new PlayerModel<>(ctx.bakeLayer(ModelLayers.PLAYER), false), 0.5F);
        this.addLayer(new EyesLayer<>(this) {
            @Override
            public RenderType renderType() {
                return EYES;
            }
        });
    }

    @Override
    public ResourceLocation getTextureLocation(HerobrineEntity entity) {
        return DefaultPlayerSkin.getDefaultSkin();
    }
}
