using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StormDiversMod.Common;
using StormDiversMod.Projectiles;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;
using Terraria.ModLoader;

namespace StormDiversMod.Items.Weapons
{
    public class TeleportBlade : ModItem
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("Teleport Sword");
            //Tooltip.SetDefault("Can switch places with an enemy, or teleports to enemy casuing explosion");
            Item.ResearchUnlockCount = -1;
            ItemID.Sets.ItemsThatAllowRepeatedRightClick[Item.type] = true;
            HeldItemLayer.RegisterData(Item.type, new DrawLayerData()
            {
                Texture = ModContent.Request<Texture2D>(Texture + "_Glow"),
                Color = () => new Color(255, 255, 255, 50) * 0.7f
            });
        }
        int aura = 0;
        public override void SetDefaults()
        {
            Item.expert = true;
            Item.damage = 60;
            Item.DamageType = DamageClass.Melee;
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 15;
            Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.value = Item.sellPrice(0, 6, 0, 0);
            Item.rare = ItemRarityID.Lime;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.useTurn = false;
            Item.knockBack = 2f;
            Item.shoot = ModContent.ProjectileType<Projectiles.TeleportSparkProj>();
            Item.shootSpeed = 22f;
            Item.noMelee = true;
            Item.noUseGraphic = false;
            aura = ModContent.ProjectileType<Projectiles.TeleportBladeAura>();
        }
        public override void UpdateInventory(Player player)
        {
            if (!player.GetModPlayer<BatEffects>().batLimit && player.GetModPlayer<TeleportBladeEffect>().Charges != 1)
                Item.SetNameOverride("Lightning Blade - " + player.GetModPlayer<TeleportBladeEffect>().Charges + " Charges");
            else
                Item.SetNameOverride("Lightning Blade - " + player.GetModPlayer<TeleportBladeEffect>().Charges + " Charge");

        }
        int chargeYpos = 0;
        public override void HoldItem(Player player)
        {
            //1 dust per charge
            Dust dust;
            for (int i = 0; i < player.GetModPlayer<TeleportBladeEffect>().Charges; i++)
            {
                dust = Terraria.Dust.NewDustPerfect(new Vector2(player.Center.X + chargeYpos, player.Center.Y - 35), 229, player.velocity, 0, default, 1f);
                chargeYpos -= 20;
                if (chargeYpos < -20)
                    chargeYpos = 20;
                dust.noGravity = true;
            }
            chargeYpos = 0;
            base.HoldItem(player);
        }
        public override bool AltFunctionUse(Player player)
        {
            if (player.GetModPlayer<TeleportBladeEffect>().Charges > 0)
                return true;
            else
                return false;
        }
        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                aura = 0;
            }
            else
            {
                aura = ModContent.ProjectileType<Projectiles.TeleportBladeAura>();
            }
            return true;
        }
        int leftorright;
        public override void UseAnimation(Player player)
        {
            player.itemAnimationMax = Item.useAnimation;//seems to fix aura issue on first swing
            if (aura != 0 && !player.ItemAnimationActive)
            {
                Vector2 mousePosition = Main.screenPosition + new Vector2(Main.mouseX, Main.mouseY);
                if (player.whoAmI == Main.myPlayer)
                {
                    Vector2 velocity = new Vector2(Math.Sign(mousePosition.X - player.Center.X), 0); // determines direction
                    int damage = (int)(player.GetTotalDamage(Item.DamageType).ApplyTo(Item.damage));
                    Projectile spawnedProj = Projectile.NewProjectileDirect(player.GetSource_ItemUse(Item), player.MountedCenter - velocity * 2, velocity * 5, aura, damage, Item.knockBack, Main.myPlayer,
                            Math.Sign(mousePosition.X - player.Center.X) * player.gravDir, player.itemAnimationMax, player.GetAdjustedItemScale(Item));
                    NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, player.whoAmI);
                }
                return;
            }
        }
        double degrees;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.controlUp) //Swap instead of teleport
                leftorright = 1;
            else
                leftorright = 0;

            if (player.altFunctionUse == 2)
            {
                if (player.ownedProjectileCounts[Item.shoot] < 1 && player.GetModPlayer<TeleportBladeEffect>().Charges > 0)
                {
                    Projectile.NewProjectile(source, new Vector2(position.X, position.Y), new Vector2(velocity.X, velocity.Y), type, damage, knockback, player.whoAmI, 0, 0, leftorright);
                    SoundEngine.PlaySound(SoundID.Item20 with { Volume = 2f, Pitch = (0.25f - (leftorright / 2)) }, player.Center);

                    //player.GetModPlayer<TeleportBladeEffect>().Charges--;
                }
            }
            else
            {
                if (player.gravDir == 1)
                degrees = Main.rand.Next(10, 171); //The degrees
                else
                degrees = Main.rand.Next(191, 350); //The degrees

                double rad = degrees * (Math.PI / 180); //Convert degrees to radians
                double dist = Main.rand.Next(100, 100); //Distance away from the player

                position.X = player.Center.X - (int)(Math.Cos(rad) * dist);
                position.Y = player.Center.Y - (int)(Math.Sin(rad) * dist);
                Vector2 velocitynew = Vector2.Normalize(new Vector2(position.X, position.Y) - new Vector2(player.Center.X, player.Center.Y)) * 3;
                if (Collision.CanHitLine(player.Center, 0, 0, position, 0, 0))
                    Projectile.NewProjectile(source, new Vector2(position.X, position.Y), new Vector2(velocitynew.X, velocitynew.Y), ModContent.ProjectileType<Projectiles.TeleportSparkProj2>(), (int)(damage * 1), knockback, player.whoAmI);
            }
            return false;
        }
        /*public override void AddRecipes()
        {
            CreateRecipe()
           .AddIngredient(ItemID.HallowedBar, 15)
           .AddIngredient(ItemID.ChlorophyteBar, 15)
           .AddTile(TileID.MythrilAnvil)
           .Register();
        }*/
        public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, float rotation, float scale, int whoAmI)
        {
            Texture2D texture = (Texture2D)Mod.Assets.Request<Texture2D>("Items/Weapons/TeleportBlade_Glow");

            spriteBatch.Draw(texture, new Vector2(Item.position.X - Main.screenPosition.X + Item.width * 0.5f, Item.position.Y - Main.screenPosition.Y + Item.height - texture.Height * 0.5f),
                new Rectangle(0, 0, texture.Width, texture.Height), Color.White, rotation, texture.Size() * 0.5f, scale, SpriteEffects.None, 0f);
        }
    }
    
    //_______________________________________________________________________________________________________________
    public class TeleportBladeEffect : ModPlayer
    {
        public int HitCounter; //charge count
        public int Charges; //How many charges
        public bool hitlimit;//for one time indication that limit is reached
        bool hashit; //has the scythe already hit, makes only one charge added per swing
        public override void ResetEffects()
        {
        }
        public override void UpdateDead()//Reset all ints and bools if dead======================
        {
            HitCounter = 0;
            Charges = 0;
            hitlimit = false;
            hashit = false;
        }
        public override void PreUpdate()
        {
            if (Player.itemAnimation == Player.itemAnimationMax && (Player.HeldItem.type == ModContent.ItemType<TeleportBlade>())) //resets bool to prevent more than one charge per swing
            {
                hashit = false;
            }
            //Main.NewText("Has been hit: " + hashit);
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (((proj.type == ModContent.ProjectileType<TeleportBladeAura>()&& !hashit) || proj.type == ModContent.ProjectileType<TeleportSparkProj2>()) && target.lifeMax > 5 && !target.friendly && target.type != NPCID.TargetDummy) //left click, add once charge per swing
            {
                if (HitCounter < 10 && Charges < 3) //Count up each hit (have to have separate or text counter includes 10 and only shows charge text on 11
                    HitCounter++;

                if (HitCounter < 10 && Charges < 3) //count up, play sound and display count text
                {
                    //SoundEngine.PlaySound(SoundID.Item93 with { Volume = 2f, Pitch = 0.5f }, Player.Center);
                    for (int i = 0; i < 3; i++)
                    {
                        var dust = Dust.NewDustDirect(Player.Center, 0, 0, 226);
                        dust.scale = 0.75f;
                        dust.velocity *= 2f;
                        dust.noGravity = true;
                    }
                    CombatText.NewText(new Rectangle((int)Player.Center.X, (int)Player.Center.Y, 12, 4), Color.Cyan, HitCounter, false);
                }
                else if (Charges < 3)
                {
                    Charges++;
                    for (int i = 0; i < 25; i++)
                    {
                        var dust = Dust.NewDustDirect(Player.Center, 0, 0, 226);
                        dust.scale = 1.25f;
                        dust.velocity *= 2f;
                        dust.noGravity = true;
                    }
                    SoundEngine.PlaySound(SoundID.Item93 with { Volume = 2f, Pitch = 0 }, Player.Center);
                    CombatText.NewText(new Rectangle((int)Player.Center.X, (int)Player.Center.Y, 12, 4), Color.DarkTurquoise, Charges, true);
                    HitCounter = 0;
                }
                hashit = true; //only show this effect once
            }
        }
    }
}
