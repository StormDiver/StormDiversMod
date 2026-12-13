using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StormDiversMod.Common;
using StormDiversMod.Items.Weapons;
using System;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace StormDiversMod.Projectiles
{
	public class TeleportSparkProj : ModProjectile
	{
		public override void SetStaticDefaults()
		{
            //DisplayName.SetDefault("Teleport Spark");
            ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
            ProjectileID.Sets.TrailCacheLength[Projectile.type] = 5;
        }
        public override void SetDefaults()
		{
			Projectile.width = 38;
			Projectile.height = 38;
			Projectile.friendly = true;
			Projectile.penetrate = 1;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.timeLeft = 30;
			Projectile.aiStyle = 0;
			Projectile.ArmorPenetration = 0;
            Projectile.tileCollide = false;
		}
        /*public override bool? CanDamage()
        {
            if (Projectile.timeLeft < 15)
                return true;
            else
                return false;
        }*/
        int TeleportType //0 = explosion, 1 = swap positions
        {
            get => (int)Projectile.ai[2];
            set => Projectile.ai[2] = value;
        }
        Vector2 dustposition;
        double degrees;
        float rotationamount;
        public override void AI()
		{
			Projectile.localAI[1]++;
            rotationamount += 25 * Projectile.direction;
            Projectile.rotation = MathHelper.ToRadians(rotationamount);

            //Spinning dust
            if (Projectile.localAI[1] >= 2) //delay dust 
            {
                degrees += 25 * Projectile.direction; //The degrees
                for (int i = 0; i < 2; i++)
                {
                    double rad = degrees * (Math.PI / 180); //Convert degrees to radians
                    double dist = 15; //Distance away from the proj

                    dustposition.X = Projectile.Center.X - (int)(Math.Cos(rad) * dist);
                    dustposition.Y = Projectile.Center.Y - (int)(Math.Sin(rad) * dist);

                    for (int j = 0; j < 5; j++)
                    {
                        float X = dustposition.X - Projectile.velocity.X / 5f * (float)j;
                        float Y = dustposition.Y - Projectile.velocity.Y / 5f * (float)j;

                        int dust = Dust.NewDust(new Vector2(X, Y), 1, 1, 229, 0, 0, 100, default, 0.9f);

                        Main.dust[dust].position.X = X;
                        Main.dust[dust].position.Y = Y;
                        Main.dust[dust].noGravity = true;
                        Main.dust[dust].velocity *= 0.2f;
                    }
                    degrees += 180; //for dust on other side
                }
            }
          
            if (TeleportType == 0) //Only for explosive teleport
			{
				for (int i = 0; i < 2; i++)
				{
					float speedY = -0.5f;
					Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

					int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 0, default, 1f);
					Main.dust[dust2].noGravity = true;
				}
			}
          
            if (Projectile.localAI[1] > 2) //Straight trail
            {
                for (int i = 0; i < 5; i++)
                {
                    float X = Projectile.Center.X - Projectile.velocity.X / 5f * (float)i;
                    float Y = Projectile.Center.Y - Projectile.velocity.Y / 5f * (float)i;

                    int dust3 = Dust.NewDust(new Vector2(X, Y), 0, 0, 229, 0, 0, 100, default, 1f);
                    Main.dust[dust3].position.X = X;
                    Main.dust[dust3].position.Y = Y;
                    Main.dust[dust3].noGravity = true;
                    Main.dust[dust3].velocity *= 0f;
                }
            }
            Projectile.alpha = 255;
        }
        public override void ModifyDamageHitbox(ref Rectangle hitbox) //expands the hurt box, but hitbox size remains the same
        {
            hitbox.Width = 28;
            hitbox.Height = 28;
            hitbox.X -= (hitbox.Width - Projectile.width) / 2;
            hitbox.Y -= (hitbox.Height - Projectile.height) / 2;
            base.ModifyDamageHitbox(ref hitbox);
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
            var player = Main.player[Projectile.owner];

            int warplimit = 50 * 16;

            var targetCenter = target.Center.ToTileCoordinates16();
            Tile teleporttile = Main.tile[targetCenter.X, targetCenter.Y]; // don't teleport if the teleport location would be in solid tiles

            if ((!teleporttile.HasTile || !Main.tileSolid[teleporttile.TileType])) //Checks if target is in valid postion
            {
                if (Vector2.Distance(player.Center, target.Center) <= warplimit && target.lifeMax > 1) //&& target.lifeMax > 5 && !target.friendly && target.type != NPCID.TargetDummy) //make it teleport to critters why not
                {
                    if (TeleportType == 0) //only for left click function
                    {
                        player.immune = true;
                        player.immuneTime = 30;
                    }

                    player.grappling[0] = -1; //Remove grapple hooks
                    player.grapCount = 0;
                    for (int p = 0; p < 1000; p++)
                    {
                        if (Main.projectile[p].active && Main.projectile[p].owner == player.whoAmI && Main.projectile[p].aiStyle == 7)
                        {
                            Main.projectile[p].Kill();
                        }
                    }
                    for (int i = 0; i < 30; i++)
                    {
                        var dust = Dust.NewDustDirect(player.position, player.width, player.height, 226);
                        dust.scale = 1.5f;
                        dust.noGravity = true;
                        dust.fadeIn = 1.5f + (float)Main.rand.Next(5) * 0.1f;
                    }
                    //Main.SetCameraLerp(0.001f, 30);//Have camera movement delay
                    Main.SetCameraLerp(0.1f, 0);//Smooth camera movement

                    player.Bottom = target.Bottom + new Vector2(0, 0); //teleport player, teleporting the bottom postion to the enemies' bottom position reduces chance of ending in tiles)

                    SoundEngine.PlaySound(SoundID.Item131, Projectile.Center);
                    float numberProjectiles = 12;
                    float rotation = MathHelper.ToRadians(180);

                    if (TeleportType == 0) //only for left click function
                    {
                        for (int j = 0; j < numberProjectiles; j++) //Lightning is just for visuals
                        {
                            Vector2 perturbedSpeed = new Vector2(0, 2f).RotatedBy(MathHelper.Lerp(-rotation, rotation, j / (numberProjectiles)));

                            float ai = Main.rand.Next(100); //Have to make them spawn from the projectile center as summoning from the enemy center makes them disappear for some reason?
                            int projID = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
                                ModContent.ProjectileType<StormLightningProj>(), 0, 0, Projectile.owner, perturbedSpeed.ToRotation(), ai);

                            Main.projectile[projID].tileCollide = false;
                            Main.projectile[projID].timeLeft = 110;
                            Main.projectile[projID].scale = 0.6f;
                        }
                        //Invisible expanding projectile deals damage once

                        int projID2 = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(0, 0),
                                ModContent.ProjectileType<TeleportSparkProj3>(), Projectile.damage * 3, 20, Projectile.owner); //max knockback

                        SoundEngine.PlaySound(SoundID.Item122 with { Volume = 2f, Pitch = 0.5f, MaxInstances = -1 }, player.Center);
                    }
                    else //right click swap positions for non-bosses
                    {
                        if (!target.boss && target.type != NPCID.TargetDummy)
                            target.Bottom = player.oldPosition + new Vector2(player.width / 2, player.height); //teleport enemy to players old location, bottom position matches player's old ground position
                        target.AddBuff(BuffID.Confused, 180);
                    }
                    
                    //warp line effects
                    Dust.QuickDustLine(player.Center, player.oldPosition + new Vector2(player.width / 2, player.height / 2), 50, Color.Turquoise); //centre to centre
                    Dust.QuickDustLine(new Vector2(player.Center.X, player.Top.Y), player.oldPosition + new Vector2(player.width / 2, player.height), 50, Color.Turquoise); //top to bottom
                    Dust.QuickDustLine(new Vector2(player.Center.X, player.Bottom.Y), player.oldPosition + new Vector2(player.width / 2, 0), 50, Color.Turquoise); //bottom to top
                    Dust.QuickDustLine(new Vector2(player.Left.X, player.Center.Y), player.oldPosition + new Vector2(player.width, player.height / 2), 50, Color.Turquoise); //left to right
                    Dust.QuickDustLine(new Vector2(player.Right.X, player.Center.Y), player.oldPosition + new Vector2(0, player.height / 2), 50, Color.Turquoise); //right to left

                    for (int i = 0; i < 30; i++)
                    {
                        var dust = Dust.NewDustDirect(player.position, player.width, player.height, 226);
                        dust.scale = 1.5f;
                        dust.noGravity = true;
                        dust.fadeIn = 1.5f + (float)Main.rand.Next(5) * 0.1f;
                    }
                    if (player.GetModPlayer<TeleportBladeEffect>().Charges > 0)
                            player.GetModPlayer<TeleportBladeEffect>().Charges--;
                    //CombatText.NewText(new Rectangle((int)player.Center.X, (int)player.Center.Y, 12, 4), Color.Teal, "Charges = " + player.GetModPlayer<TeleportBladeEffect>().Charges, true);
                }
            }
        }
		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.Kill();
			return true;
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 20; i++)
			{
				Vector2 dustspeed = new Vector2(0, 0.75f).RotatedByRandom(MathHelper.ToRadians(360));

				int dust2 = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, 226, dustspeed.X, dustspeed.Y, 229, default, 1f);
				Main.dust[dust2].noGravity = true;
			}
            if (Projectile.timeLeft == 0)
                SoundEngine.PlaySound(SoundID.Item93 with { Volume = 1f, Pitch = 0.25f }, Projectile.Center);

        }
        public override bool PreDraw(ref Color lightColor)
        {
            Main.instance.LoadProjectile(Projectile.type);
            Texture2D texture = TextureAssets.Projectile[Projectile.type].Value;

            Vector2 drawOrigin = new Vector2(texture.Width * 0.5f, Projectile.height * 0.5f);
            for (int k = 0; k < Projectile.oldPos.Length; k++)
            {
                Vector2 drawPos = (Projectile.oldPos[k] - Main.screenPosition) + drawOrigin + new Vector2(0, Projectile.gfxOffY);
                Color color = Projectile.GetAlpha(Color.Violet) * ((Projectile.oldPos.Length - k) / (float)Projectile.oldPos.Length);
                Main.EntitySpriteDraw(texture, drawPos, null, color, Projectile.oldRot[k], drawOrigin, Projectile.scale, Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }
            return true;
        }
        public override Color? GetAlpha(Color lightColor)
		{
            if (TeleportType == 0)
			return Color.White;
            else
                return Color.Cyan;
        }
    }
    //_________________________________________________________________
    public class TeleportSparkProj2 : ModProjectile //Non-teleporting gravity obeying
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("Teleport Blade Spark");
            ProjectileID.Sets.TrailingMode[Projectile.type] = 0;
            Main.projFrames[Projectile.type] = 4;
        }
        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.penetrate = 1;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.timeLeft = 90;
            Projectile.aiStyle = 14;
        }
        public override bool? CanDamage()
        {
            if (Projectile.timeLeft > 80)
                return false;
            else
                return true;
        }
        public override void AI()
        {
            Projectile.localAI[1]++;

            if (Projectile.localAI[1] >= 6)
            {
                for (int i = 0; i < 3; i++)
                {
                    float speedY = -0.75f;

                    Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                    int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1f);
                    Main.dust[dust2].noGravity = true;
                }

                Projectile.localAI[1] = 0;
            }
            Dust dust;
            dust = Terraria.Dust.NewDustPerfect(Projectile.Center, 226, new Vector2(0f, 0f), 0, new Color(255, 255, 255), 1f);
            dust.noGravity = true;

            Projectile.frameCounter++;
            if (Projectile.frameCounter >= 5)
            {
                Projectile.frame++;
                Projectile.frame %= 4;
                Projectile.frameCounter = 0;
            }
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {

        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.Kill();
            return true;
        }
        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 dustspeed = new Vector2(0, 0.75f).RotatedByRandom(MathHelper.ToRadians(360));

                int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1f);
                Main.dust[dust2].noGravity = true;
            }
        }
        public override Color? GetAlpha(Color lightColor)
        {
            return Color.White;
        }
    }
    //____________________________________________Explosion
    public class TeleportSparkProj3 : ModProjectile //used for damage instead of lightning in explosions
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("Overloaded Lightning Explosion");
        }
        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.aiStyle = -1;

            Projectile.friendly = true;

            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.scale = 1f;
            Projectile.knockBack = 0;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.extraUpdates = 1;
        }
        float knockbackamount;
        public override void OnSpawn(IEntitySource source)
        {
            knockbackamount = Projectile.knockBack;
            Projectile.damage += 4; //Loses 4 damage per frame, buffer for first frame spawned
        }
        public override void AI()
        {
            Projectile.knockBack = 0;
            Projectile.velocity.X = 0;
            Projectile.velocity.Y = 0;

            //increases size and keeps it in place
            Projectile.width += 8;
            Projectile.height += 8;
            Projectile.position.X -= 4f;
            Projectile.position.Y -= 4f;

            if (Projectile.width >= 256)//kill when size limit is reached
            {
                Projectile.Kill();
            }

            Projectile.damage -= 4; //reduce damage over time
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.knockBackResist > 0)
            {
                float npcdistance = Vector2.Distance(target.Center, Projectile.Center);

                float npclaunchspeed = knockbackamount * target.knockBackResist;
                Vector2 npclaunchvelocity = Vector2.Normalize(new Vector2(Projectile.Center.X, Projectile.Center.Y) - new Vector2(target.Center.X, target.Center.Y)) * npclaunchspeed;

                target.velocity.X = -npclaunchvelocity.X;
                target.velocity.Y = -npclaunchspeed / 2;
            }
        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            return false;
        }
        public override void OnKill(int timeLeft)
        {

        }
    }
}
	

