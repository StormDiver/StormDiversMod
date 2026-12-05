using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StormDiversMod.Common;
using StormDiversMod.Items.Accessory;
using StormDiversMod.NPCs;
using StormDiversMod.Projectiles.SentryProjs;
using System;
using System.Reflection;
using System.Security.Policy;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace StormDiversMod.Projectiles
{
	public class StormAccessProj : ModProjectile
	{
		public override void SetStaticDefaults()
		{
			//DisplayName.SetDefault("Storm Portal");
			Main.projFrames[Projectile.type] = 1;
            ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
            ProjectileID.Sets.TrailCacheLength[Projectile.type] = 6;
        }
		public override void SetDefaults()
		{

			Projectile.width = 38;
			Projectile.height = 38;
			Projectile.friendly = true;
			Projectile.ignoreWater = false;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 999999999;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
			DrawOffsetX = 0;
			Projectile.alpha = 0;
			Projectile.DamageType = DamageClass.Generic;
		}
		public override bool? CanDamage()
		{
			return false;
		}
		float movespeed = 10; //Speed of the proj

		Vector2 projpos;
		int cooldown;
		Vector2 mousepos;
        Vector2 dustposition;
        double degrees;
        int accesstype = 3; //start at slot 3 (Accessory 1)
        bool hidden;

		public override void AI()
		{
			Player player = Main.player[Projectile.owner];
			bool collision = Collision.CanHit(player.Center, 0, 0, Main.MouseWorld, 0, 0); //Positioning the portal requires this, returning it does not

			//dust:
			if (!hidden || Projectile.ai[0] == 1)
			{
				degrees += 10; //The degrees
				for (int i = 0; i < 3; i++)
				{
					double rad = degrees * (Math.PI / 180); //Convert degrees to radians
					double dist = 18; //Distance away from the player

					dustposition.X = Projectile.Center.X - (int)(Math.Cos(rad) * dist);
					dustposition.Y = Projectile.Center.Y - (int)(Math.Sin(rad) * dist);

					for (int j = 0; j < 5; j++)
					{
						float X = dustposition.X - Projectile.velocity.X / 5f * (float)j;
						float Y = dustposition.Y - Projectile.velocity.Y / 5f * (float)j;

						int dust = Dust.NewDust(new Vector2(X, Y), 1, 1, 226, 0, 0, 100, default, 0.75f);

						Main.dust[dust].position.X = X;
						Main.dust[dust].position.Y = Y;
						Main.dust[dust].noGravity = true;
						Main.dust[dust].velocity *= 0;
					}
					degrees += 120; //for dust on other side
				}
			}
			//LocalAI 0  = orbit position
			//LocalAI 1 = one frame used to get starting position

			//Ai 0 = What mode proj is in
			//Ai 1 = Shoottime

			Projectile.rotation += 0.1745f;

			if (Projectile.ai[0] == 0) //Passive Mode
			{
				Projectile.ai[1] = 0; //reset shoottime
				Projectile.localAI[1] = 0; //First frame to get postion
				if (Projectile.owner == Main.myPlayer)
				{
					float distance = Vector2.Distance(player.Center, Projectile.Center);

					Projectile.localAI[0] += 2;  //Rotation

					movespeed = distance / 10 + 0.5f;

                    //Factors for calculations
                    double deg = (Projectile.localAI[0] - 90);
                    double rad = deg * (Math.PI / 180);
                    double dist = 75; //Distance away from the player

                    //position
                    projpos.X = (int)(Math.Cos(rad) * dist);
                    projpos.Y = (int)(Math.Sin(rad) * dist);

                    Vector2 moveTo = player.Center;
					Vector2 move = moveTo - Projectile.Center + new Vector2(projpos.X, projpos.Y); //Postion around player
					float magnitude = (float)Math.Sqrt(move.X * move.X + move.Y * move.Y);
					if (magnitude > movespeed)
					{
						move *= movespeed / magnitude;
					}
					Projectile.velocity = move;
				}
				for (int i = 0; i < 7; i++) //Go through all 7 accessory slots (slot 3 - 8) (only hide in passive mode)
				{
					if (player.armor[accesstype].type != ModContent.ItemType<StormCoil>()) //is the accessory in the slot?
					{
						accesstype++; //if not, check next slot
					}
					else if (player.hideVisibleAccessory[accesstype] && player.armor[accesstype].type == ModContent.ItemType<StormCoil>()) //if so, is the slot set to be hidden?
					{
						hidden = true; //if so, hide sprite and disable dust
						Projectile.hide = true;
					}
					else if (!player.hideVisibleAccessory[accesstype] && player.armor[accesstype].type == ModContent.ItemType<StormCoil>()) //if not show sprite and dust
					{
						hidden = false;
						Projectile.hide = false;
					}
				}
				//Main.NewText("Slot: " + accesstype, 220, 63, 139);
				accesstype = 3; //reset to slot 3
			}

			if (Projectile.ai[0] == 1) //Attack mode
			{
				hidden = false;
				Projectile.hide = false;

				if (Projectile.owner == Main.myPlayer)
				{
					mousepos = new Vector2(Main.MouseWorld.X, Main.MouseWorld.Y); //Set position always

					float distance = Vector2.Distance(mousepos, Projectile.Center);

					Projectile.ai[1]++; //increase shoottime
					Projectile.localAI[0] = -10; //Reset rotation
					movespeed = distance / 10 + 1.5f;

					Vector2 moveTo = Main.MouseWorld;
					Vector2 move = moveTo - Projectile.Center + new Vector2(0, 0); //Postion around player
					float magnitude = (float)Math.Sqrt(move.X * move.X + move.Y * move.Y);

					if (magnitude > movespeed)
					{
						move *= movespeed / magnitude;
					}
					Projectile.velocity = move;
				}
			}
			//return to player if distance is too great
			float speeddistance = (float)System.Math.Sqrt((double)((player.Center.X - Projectile.Center.X) * (player.Center.X - Projectile.Center.X) + (player.Center.Y - Projectile.Center.Y) * (player.Center.Y - Projectile.Center.Y)));
			if (speeddistance > 2000 && Projectile.ai[0] == 1)
			{
				Projectile.ai[0] = 0;
				cooldown = 0;
				SoundEngine.PlaySound(SoundID.Item93, player.Center);
			}

			cooldown++;
			if (Projectile.owner == Main.myPlayer)
			{
				/*int xcursor = (int)(Main.MouseWorld.X / 16);
				int ycursor = (int)(Main.MouseWorld.Y / 16);
				Tile tile = Main.tile[xcursor, ycursor];*/

				if (player.controlUseTile && player.noThrow == 0 && ((player.controlUp && Projectile.ai[0] == 0 && collision) || (player.controlDown && Projectile.ai[0] == 1)) && cooldown >= 30)//switch between passive and attack
				{
					for (int i = 0; i < 25; i++)
					{
						int dustIndex = Dust.NewDust(Projectile.Center, 0, 0, 226, 0f, 0f, 0, default, 1.5f);
						Main.dust[dustIndex].velocity *= 3;

						Main.dust[dustIndex].noGravity = true;
					}
					SoundEngine.PlaySound(SoundID.Item93, player.Center);

					cooldown = 0;
					Projectile.ai[0]++;//Go to next movement postion
				}
			}

			if (Projectile.ai[0] >= 2) //Reset back to first pos
			{
				Projectile.ai[0] = 0;
			}
			//shoot
			for (int i = 0; i < 200; i++)
			{
				/*if (player.HasMinionAttackTargetNPC && Vector2.Distance(Projectile.Center, Main.npc[player.MinionAttackTargetNPC].Center) <= shootrange && Collision.CanHitLine(Projectile.Center, 0, 0, Main.npc[player.MinionAttackTargetNPC].Center, 0, 0))
                {
                    target = Main.npc[player.MinionAttackTargetNPC];
                }
                else*/

				NPC target = Main.npc[i];

				if (Vector2.Distance(Projectile.Center, target.Center) <= 300 && !target.friendly && target.active && !target.dontTakeDamage && target.lifeMax > 5 && target.CanBeChasedBy() && target.type != NPCID.TargetDummy)
				{
					if (Collision.CanHitLine(Projectile.Center, 0, 0, target.Center, 0, 0) && Collision.CanHitLine(Projectile.Center, 0, 0, player.Center, 0, 0))
					{
						target.TargetClosest(true);
						float projspeed = 4;
						Vector2 velocity = Vector2.Normalize(new Vector2(target.Center.X, target.Center.Y) - new Vector2(Projectile.Center.X, Projectile.Center.Y)) * projspeed;
						Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedByRandom(MathHelper.ToRadians(0));
						if (Projectile.ai[1] > 30)
						{
							for (int j = 0; j < 30; j++)
							{
								int dust2 = Dust.NewDust(new Vector2(Projectile.Center.X - 16, Projectile.Center.Y - 16), 32, 32, 226, 0, 0, 130, default, 1f);
								Main.dust[dust2].noGravity = true;
								Main.dust[dust2].velocity *= 2f;
							}

							Dust dust;
							dust = Terraria.Dust.NewDustPerfect(Projectile.Center, 111, new Vector2(0f, 0f), 0, new Color(255, 255, 255), 2.5f);
							dust.noGravity = true;

							//Projectile.NewProjectile(Projectile.Center.X, Projectile.Top.Y + 14, perturbedSpeed.X, perturbedSpeed.Y, mod.ProjectileType("MagmaSentryProj2"), Projectile.damage, Projectile.knockBack, Main.myPlayer, 0f, 0f);
							SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.4f, Pitch = 0.5f }, Projectile.Center);

							float ai = Main.rand.Next(100);
							int projID = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
								ModContent.ProjectileType<StormLightningProj>(), 65, .5f, Projectile.owner, perturbedSpeed.ToRotation(), ai);
							Main.projectile[projID].timeLeft = 110;
							Main.projectile[projID].scale = 0.6f;

							Projectile.ai[1] = 0;
						}
					}
				}
			}
			if (player.GetModPlayer<EquipmentEffects>().stormBossAccess == false || player.dead)
			{
				Projectile.Kill();
				return;
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			return false;
		}
		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item122 with {Volume = 0.5f}, Projectile.Center);
			for (int i = 0; i < 30; i++)
			{
				float speedY = -3f;

				Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

				int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 0.75f);
				Main.dust[dust2].noGravity = true;
			}
		}
		public override Color? GetAlpha(Color lightColor)
		{
			Color color = Color.White;
			color.A = 150;
			return color;
		}
        public override bool PreDraw(ref Color lightColor)
        {
            Main.instance.LoadProjectile(Projectile.type);
            Texture2D texture = TextureAssets.Projectile[Projectile.type].Value;

            Vector2 drawOrigin = new Vector2(texture.Width * 0.5f, Projectile.height * 0.5f);
            for (int k = 0; k < Projectile.oldPos.Length; k++)
            {
                Vector2 drawPos = (Projectile.oldPos[k] - Main.screenPosition) + drawOrigin + new Vector2(0f, Projectile.gfxOffY);
                Color color = Projectile.GetAlpha(lightColor) * ((Projectile.oldPos.Length - k) / (float)Projectile.oldPos.Length);
                Main.EntitySpriteDraw(texture, drawPos, null, color, Projectile.oldRot[k], drawOrigin, Projectile.scale, Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }
            return true;
        }
    }
}
