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
	//____________________________________________________Melee weapon
	public class StormKnifeProj : ModProjectile
	{
		public override void SetStaticDefaults()
		{
			//DisplayName.SetDefault("Overloaded Knife");
			ProjectileID.Sets.TrailingMode[Projectile.type] = 0;
			ProjectileID.Sets.TrailCacheLength[Projectile.type] = 5;
		}

		public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.light = 0.6f;
			Projectile.friendly = true;

			Projectile.aiStyle = 2;
			Projectile.penetrate = 1;
			Projectile.tileCollide = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
			Projectile.timeLeft = 300;
			DrawOffsetX = 0;
			DrawOriginOffsetY = 0;
			Projectile.extraUpdates = 1;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			return true;
		}


		public override void AI()
		{
			Projectile.rotation = (float)Math.Atan2((double)Projectile.velocity.Y, (double)Projectile.velocity.X) + 1.57f;

			if (Main.rand.Next(3) == 0)
			{
				var dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, 226);
				dust.noGravity = true;
				dust.scale = 0.75f;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			SoundEngine.PlaySound(SoundID.Item92, Projectile.Center);

			float xpos = (Main.rand.NextFloat(-50, 50));

			float ai = Main.rand.Next(100);

			Vector2 rotation = -new Vector2(target.Center.X - xpos, target.Center.Y - 500) + target.Center;

			int projID = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(target.Center.X - xpos, target.Center.Y - 500), new Vector2(xpos * 0.02f, 5),
				ModContent.ProjectileType<Projectiles.StormLightningProj>(), Projectile.damage, .5f, Main.myPlayer, rotation.ToRotation(), ai);
			Main.projectile[projID].scale = 1;
			Main.projectile[projID].penetrate = 2;
			Main.projectile[projID].timeLeft = 190;
			Main.projectile[projID].DamageType = DamageClass.Melee;
			Main.projectile[projID].tileCollide = false;


			for (int i = 0; i < 25; i++)
			{
				float speedY = -3f;

				Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

				int dust2 = Dust.NewDust(new Vector2(target.Center.X - xpos, target.Center.Y - 500), 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1.5f);
				Main.dust[dust2].noGravity = true;
			}

		}
		public override void OnKill(int timeLeft)
		{

			SoundEngine.PlaySound(SoundID.NPCHit53 with {Volume = 0.5f, Pitch = -0.5f, MaxInstances = 0}, Projectile.Center);

			for (int i = 0; i < 20; i++)
			{
				float speedY = -3f;

				Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

				int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1.5f);
				Main.dust[dust2].noGravity = true;
			}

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
				Main.EntitySpriteDraw(texture, drawPos, null, color, Projectile.rotation, drawOrigin, Projectile.scale, SpriteEffects.None, 0);
			}

			return true;

		}

	}
	//_______________________________________________ Grenade
	public class StormGrenadeProj : ModProjectile
	{
		public override void SetStaticDefaults()
		{
			//DisplayName.SetDefault("Overloaded Grenade");
			ProjectileID.Sets.TrailingMode[Projectile.type] = 0;
			ProjectileID.Sets.TrailCacheLength[Projectile.type] = 5;
		}
		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 22;
			Projectile.friendly = true;
			Projectile.penetrate = 1;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.timeLeft = 60;
			Projectile.aiStyle = 14;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}
		int extraTime = 50; //Grants extra time for larger explosions (negative values = more time)
		float lightningSpeed = 1.4f; //Speed to fire out visual lightning
		int dustYspeed = 10; //dust speed
        Item ammotype; //custom ammo
        public override void OnSpawn(IEntitySource source)
        {
			//Main.NewText("Size is: " + Projectile.ai[1], Color.Green);
        }
        public override void AI()
		{
			Projectile.localAI[1]++;
			if (Main.rand.Next(1) == 0)
			{
				var dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, 226);
				dust.noGravity = true;
				dust.scale = 0.75f;
			}
			if (Projectile.localAI[1] % 10 == 0)
			{
				for (int i = 0; i < 20; i++)
				{
					float speedY = -3f;

					Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

					int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 0.75f);
					Main.dust[dust2].noGravity = true;
				}
			}
			switch (Projectile.ai[1]) //set range here
			{
				case 0:
					extraTime = 50;
					lightningSpeed = 1.2f;
					dustYspeed = 10;
					break;
				case 1:
					extraTime = 0;
					lightningSpeed = 1.5f;
					dustYspeed = 12;
					break;
				case 2:
					extraTime = -50;
					lightningSpeed = 1.75f;
					dustYspeed = 14;
					break;
				case 3: //Unused
					extraTime = -100;
					lightningSpeed = 2f;
					dustYspeed = 16;
					break;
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
			if (Projectile.owner == Main.myPlayer)
			{
				SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);
				float numberProjectiles = 12;
				float rotation = MathHelper.ToRadians(180);

				for (int j = 0; j < numberProjectiles; j++) //Lightning is just for visuals
				{
					Vector2 perturbedSpeed = new Vector2(0, lightningSpeed).RotatedBy(MathHelper.Lerp(-rotation, rotation, j / (numberProjectiles)));

					float ai = Main.rand.Next(100);
					int projID = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
						ModContent.ProjectileType<StormLightningProj>(), 0, 0, Projectile.owner, perturbedSpeed.ToRotation(), ai); 

					Main.projectile[projID].tileCollide = false;
					Main.projectile[projID].scale = 0.7f;
                    Main.projectile[projID].timeLeft = 130;
                    Main.projectile[projID].DamageType = DamageClass.Ranged;
				}

				//Invisible expanding projectile deals damage
				int projID2 = Projectile.NewProjectile(Projectile.GetSource_FromThis(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(0, 0),
						ModContent.ProjectileType<StormExplosionProj>(), Projectile.damage, Projectile.knockBack, Projectile.owner, extraTime); //add 50 onto the timer for rocket I, 0 for rocket III, and -50 for Mini nukes

				Main.projectile[projID2].extraUpdates = 2;
				Main.projectile[projID2].DamageType = DamageClass.Ranged;

				for (int i = 0; i < 50; i++)
				{
					Vector2 dustspeed = new Vector2(0, dustYspeed).RotatedByRandom(MathHelper.ToRadians(360));

					int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1.5f);
					Main.dust[dust2].noGravity = true;
				}
                
                Dust dust = Terraria.Dust.NewDustPerfect(Projectile.Center, 226, new Vector2(0f, 0f), 0, new Color(255, 255, 255), 1.5f);
                dust.noGravity = true;
            }
        }
		public override Color? GetAlpha(Color lightColor)
		{
			return Color.White;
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
				Main.EntitySpriteDraw(texture, drawPos, null, color, Projectile.rotation, drawOrigin, Projectile.scale, SpriteEffects.None, 0);
			}
			return true;
		}
	}
    //____________________________________________Explosion
    public class StormExplosionProj : ModProjectile //used for damage instead of lightning in explosions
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
            Projectile.localNPCHitCooldown = 15;
        }
        float knockbackamount;
        public override void OnSpawn(IEntitySource source)
        {
            knockbackamount = Projectile.knockBack;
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
            Projectile.ai[0] += 8;
            //Projectile.scale += 0.1f;
            if (Projectile.ai[0] > 250)//kill when timer is reached, when fired from launcher grenades timer starts at 50/0/-50/-100
            {
                Projectile.Kill();
            }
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
    //_____________________________________________ Lightning
    public class StormLightningProj : ModProjectile
	{
		public override void SetStaticDefaults()
		{
			//DisplayName.SetDefault("Overloaded Lightning");
			ProjectileID.Sets.SentryShot[Projectile.type] = true;

		}
		public override void SetDefaults()
		{

			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.aiStyle = 88;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.friendly = true;
			Projectile.ignoreWater = true;
			Projectile.tileCollide = true;
			Projectile.alpha = 255;
			Projectile.penetrate = -1;
			Projectile.extraUpdates = 4;
			Projectile.timeLeft = 300;
			Projectile.scale = 0.75f;
	
			ProjectileID.Sets.TrailingMode[Projectile.type] = 1;
			ProjectileID.Sets.TrailCacheLength[Projectile.type] = 20;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;

		}
		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			if (Projectile.localAI[1] < 1f)
			{
				Projectile.localAI[1] += 2f;
				Projectile.position += Projectile.velocity;
				Projectile.velocity = Vector2.Zero;
			}
			return false;
		}
		public override bool? Colliding(Rectangle myRect, Rectangle targetRect)
		{
			for (int i = 0; i < Projectile.oldPos.Length && (Projectile.oldPos[i].X != 0f || Projectile.oldPos[i].Y != 0f); i++)
			{
				myRect.X = (int)Projectile.oldPos[i].X;
				myRect.Y = (int)Projectile.oldPos[i].Y;
				if (myRect.Intersects(targetRect))
				{
					return true;
				}
			}
			return false;
		}
		public override bool PreDraw(ref Color lightColor)
		{
			Color color = Lighting.GetColor((int)((double)Projectile.position.X + (double)Projectile.width * 0.5) / 16, (int)(((double)Projectile.position.Y + (double)Projectile.height * 0.5) / 16.0));
			Vector2 end = Projectile.position + new Vector2(Projectile.width, Projectile.height) / 2f + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
			Texture2D tex = TextureAssets.Projectile[Projectile.type].Value;
			Projectile.GetAlpha(color);
			Vector2 vector = new Vector2(Projectile.scale) / 2f;
			for (int i = 0; i < 2; i++)
			{
				float num = ((Projectile.localAI[1] == -1f || Projectile.localAI[1] == 1f) ? (-0.2f) : 0f);
				if (i == 0)
				{
					vector = new Vector2(Projectile.scale) * (0.5f + num);
					DelegateMethods.c_1 = new Color(34, 221, 151, 0) * 0.5f;
				}
				else
				{
					vector = new Vector2(Projectile.scale) * (0.3f + num);
					DelegateMethods.c_1 = new Color(255, 255, 255, 0) * 0.5f;
				}
				DelegateMethods.f_1 = 1f;
				for (int j = Projectile.oldPos.Length - 1; j > 0; j--)
				{
					if (!(Projectile.oldPos[j] == Vector2.Zero))
					{
						Vector2 start = Projectile.oldPos[j] + new Vector2(Projectile.width, Projectile.height) / 2f + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
						Vector2 end2 = Projectile.oldPos[j - 1] + new Vector2(Projectile.width, Projectile.height) / 2f + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
						Utils.DrawLaser(Main.spriteBatch, tex, start, end2, vector, DelegateMethods.LightningLaserDraw);
					}
				}
				if (Projectile.oldPos[0] != Vector2.Zero)
				{
					DelegateMethods.f_1 = 1f;
					Vector2 start2 = Projectile.oldPos[0] + new Vector2(Projectile.width, Projectile.height) / 2f + Vector2.UnitY * Projectile.gfxOffY - Main.screenPosition;
					Utils.DrawLaser(Main.spriteBatch, tex, start2, end, vector, DelegateMethods.LightningLaserDraw);
				}
			}
			return false;
		}
		public override void AI()
		{
			if (Projectile.scale > 0.05f)
			{
				Projectile.scale -= 0.005f;
			}
			else
			{
				Projectile.timeLeft = 0;
			}
		
			if (Projectile.localAI[1] == 0f && Projectile.ai[0] >= 900f)
			{
				Projectile.ai[0] -= 1000f;
				Projectile.localAI[1] = -1f;
			}
			int frameCounter = Projectile.frameCounter;
			Projectile.frameCounter = frameCounter + 1;
			if (!Main.dedServ)
			{
				Lighting.AddLight(Projectile.Center, 0.3f, 0.45f, 0.5f);
			}
			if (Projectile.velocity == Vector2.Zero)
			{
				if (Projectile.frameCounter >= Projectile.extraUpdates * 2)
				{
					Projectile.frameCounter = 0;
					bool flag = true;
					for (int i = 1; i < Projectile.oldPos.Length; i++)
					{
						if (Projectile.oldPos[i] != Projectile.oldPos[0])
						{
							flag = false;
						}
					}
					if (flag)
					{
						Projectile.Kill();
						return;
					}
				}
				if (Main.rand.Next(Projectile.extraUpdates) == 0)
				{
					for (int j = 0; j < 2; j++)
					{
						float num = Projectile.rotation + ((Main.rand.Next(2) == 1) ? (-1f) : 1f) * ((float)Math.PI / 2f);
						float num2 = (float)Main.rand.NextDouble() * 0.8f + 1f;
						Vector2 vector = new Vector2((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2);
						int num3 = Dust.NewDust(Projectile.Center, 0, 0, 226, vector.X, vector.Y);
						Main.dust[num3].noGravity = true;
						Main.dust[num3].scale = 1.2f;
					}
					if (Main.rand.Next(5) == 0)
					{
						Vector2 vector2 = Projectile.velocity.RotatedBy(1.5707963705062866) * ((float)Main.rand.NextDouble() - 0.5f) * Projectile.width;
						int num4 = Dust.NewDust(Projectile.Center + vector2 - Vector2.One * 4f, 8, 8, 31, 0f, 0f, 100, default(Color), 1.5f);
						Dust dust = Main.dust[num4];
						dust.velocity *= 0.5f;
						Main.dust[num4].velocity.Y = 0f - Math.Abs(Main.dust[num4].velocity.Y);
					}
				}
			}
			else
			{
				if (Projectile.frameCounter < Projectile.extraUpdates * 2)
				{
					return;
				}
				Projectile.frameCounter = 0;
				float num5 = Projectile.velocity.Length();
				UnifiedRandom unifiedRandom = new UnifiedRandom((int)Projectile.ai[1]);
				int num6 = 0;
				Vector2 spinningpoint = -Vector2.UnitY;
				while (true)
				{
					int num7 = unifiedRandom.Next();
					Projectile.ai[1] = num7;
					num7 %= 100;
					float f = (float)num7 / 100f * ((float)Math.PI * 2f);
					Vector2 vector3 = f.ToRotationVector2();
					if (vector3.Y > 0f)
					{
						vector3.Y *= -1f;
					}
					bool flag2 = false;
					if (vector3.Y > -0.02f)
					{
						flag2 = true;
					}
					if (vector3.X * (float)(Projectile.extraUpdates + 2) * 2f * num5 + Projectile.localAI[0] > 40f)
					{
						flag2 = true;
					}
					if (vector3.X * (float)(Projectile.extraUpdates + 2) * 2f * num5 + Projectile.localAI[0] < -40f)
					{
						flag2 = true;
					}
					if (flag2)
					{
						if (num6++ >= 100)
						{
							Projectile.velocity = Vector2.Zero;
							/*if (Projectile.localAI[1] < 1f)
							{
								Projectile.localAI[1] += 2f;
							}*/
							Projectile.localAI[1] = 1f;
							break;
						}
						continue;
					}
					spinningpoint = vector3;
					break;
				}
				if (Projectile.velocity != Vector2.Zero)
				{

					Projectile.localAI[0] += spinningpoint.X * (float)(Projectile.extraUpdates + 1) * 2f * num5;
					Projectile.velocity = spinningpoint.RotatedBy(Projectile.ai[0] + (float)Math.PI / 2f) * num5;
					Projectile.rotation = Projectile.velocity.ToRotation() + (float)Math.PI / 2f;
				}
			}
		}
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
			Projectile.damage = (Projectile.damage * 8) / 10;
        }
        public override void OnKill(int timeLeft)
		{
			if (Main.rand.Next(50) == 0)
			{
				float num = Projectile.rotation + ((Main.rand.Next(2) == 1) ? (-1f) : 1f) * ((float)Math.PI / 2f);
				float num2 = (float)Main.rand.NextDouble() * 0.8f + 1f;
				Vector2 vector = new Vector2((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2);
				int num3 = Dust.NewDust(Projectile.Center, 0, 0, 226, vector.X, vector.Y);
				Main.dust[num3].noGravity = true;
				Main.dust[num3].scale = 1.2f;
			}
		}
	}
	//_________________________________________________________________
    public class StormStaffProj : ModProjectile
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("StormLightningBolt");
            Main.projFrames[Projectile.type] = 4;
        }

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;

            Projectile.friendly = true;
            Projectile.scale = 1f;
            Projectile.tileCollide = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.aiStyle = 0;

            Projectile.timeLeft = 300;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.extraUpdates = 3;
        }
        public override bool? CanHitNPC(NPC target)
        {
            if (target.GetGlobalNPC<NPCEffects>().stormimmunetime > 0 || target.friendly || target.type == ModContent.NPCType<XSentryTarget>()) //Npcs immune to explosion when activating it
            {
                return false;
            }
            else
            {
                return true;
            }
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

                    int dust2 = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, 226, dustspeed.X, dustspeed.Y, 229, default, 1f);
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
        int targetlimit;
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            SoundEngine.PlaySound(SoundID.NPCHit53 with { Volume = 0.5f, Pitch = -0.1f, MaxInstances = 0 }, Projectile.Center);

            Projectile.ai[2]++;
            if (Projectile.ai[2] <= 1)// one set
            {
                target.GetGlobalNPC<NPCEffects>().stormimmunetime = 5;// makes sure the enemy that summons the proj can't get hit by it
                for (int i = 0; i < Main.maxNPCs; i++) //Shoots sand at one enemy
                {
                    NPC npctarget = Main.npc[i];

                    npctarget.TargetClosest(true);
                    if (Vector2.Distance(Projectile.Center, npctarget.Center) <= 250 && !npctarget.friendly && npctarget.active && !npctarget.dontTakeDamage && npctarget.lifeMax > 5 && npctarget.type != NPCID.TargetDummy
                        && Collision.CanHit(Projectile.Center, 0, 0, npctarget.Center, 0, 0) && npctarget.GetGlobalNPC<NPCEffects>().stormimmunetime == 0 && targetlimit <= 2) //3 limit
                    {
                        targetlimit++;

                        Vector2 velocity = Vector2.Normalize(new Vector2(npctarget.Center.X, npctarget.Center.Y) - new Vector2(Projectile.Center.X, Projectile.Center.Y)) * 10;

                        int ProjID = Projectile.NewProjectile(npctarget.GetSource_FromAI(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(velocity.X, velocity.Y), ModContent.ProjectileType<Projectiles.StormStaffProj>(), Projectile.damage / 3, 0.5f, Main.myPlayer);
                        Main.projectile[ProjID].ai[2] = Projectile.ai[2];
                        Main.projectile[ProjID].timeLeft = 120;
                        Main.projectile[ProjID].ArmorPenetration = 20;
                        Main.projectile[ProjID].extraUpdates = 10;

                    }
                }
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SoundEngine.PlaySound(SoundID.NPCHit53 with { Volume = 0.5f, Pitch = -0.1f, MaxInstances = 0 }, Projectile.Center);

            Projectile.ai[2]++;
            if (Projectile.ai[2] <= 1)// one set
            {
                for (int i = 0; i < Main.maxNPCs; i++) //Shoots sand at one enemy
                {
                    NPC npctarget = Main.npc[i];

                    npctarget.TargetClosest(true);
                    if (Vector2.Distance(Projectile.Center, npctarget.Center) <= 250 && !npctarget.friendly && npctarget.active && !npctarget.dontTakeDamage && npctarget.lifeMax > 5 && npctarget.type != NPCID.TargetDummy
                        && Collision.CanHit(Projectile.Center, 0, 0, npctarget.Center, 0, 0) && npctarget.GetGlobalNPC<NPCEffects>().stormimmunetime == 0 && targetlimit <= 0) //4 limit
                    {
                        targetlimit++;

                        Vector2 velocity = Vector2.Normalize(new Vector2(npctarget.Center.X, npctarget.Center.Y) - new Vector2(Projectile.Center.X, Projectile.Center.Y)) * 10;

                        int ProjID = Projectile.NewProjectile(npctarget.GetSource_FromAI(), new Vector2(Projectile.Center.X, Projectile.Center.Y), new Vector2(velocity.X, velocity.Y), ModContent.ProjectileType<Projectiles.StormStaffProj>(), Projectile.damage, 0, Main.myPlayer);
                        Main.projectile[ProjID].ai[2] = Projectile.ai[2];
                        Main.projectile[ProjID].timeLeft = 120;
                        Main.projectile[ProjID].ArmorPenetration = 20;
                        Main.projectile[ProjID].extraUpdates = 10;
                    }
                }
            }
            Projectile.Kill();
            return false;
        }
        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 15; i++)
            {
                var dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, 229, Projectile.velocity.X * 0.4f, Projectile.velocity.Y * 0.4f, 100, default, 1.2f);
                dust.noGravity = true;
            }
            for (int i = 0; i < 20; i++)
            {
                Vector2 dustspeed = new Vector2(0, 2).RotatedByRandom(MathHelper.ToRadians(360));

                int dust2 = Dust.NewDust(Projectile.Center, 0, 0, 226, dustspeed.X, dustspeed.Y, 229, default, 1f);
                Main.dust[dust2].noGravity = true;
            }
        }
        public override Color? GetAlpha(Color lightColor)
        {
            return Color.White;
        }
    }
}
