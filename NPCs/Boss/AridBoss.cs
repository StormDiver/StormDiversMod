using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Steamworks;
using StormDiversMod.Buffs;
using StormDiversMod.Common;
using StormDiversMod.Items.BossTrophy;
using StormDiversMod.Items.Materials;
using StormDiversMod.Items.Pets;
using StormDiversMod.Items.Weapons;
using StormDiversMod.zAprilFools;
using StormDiversMod.NPCs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Generation;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ModLoader.Utilities;
using static Terraria.ModLoader.ModContent;

namespace StormDiversMod.NPCs.Boss
{
    [AutoloadBossHead]
    public class AridBoss : ModNPC
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("Ancient Husk"); // Automatic from .lang files
                                                     // make sure to set this for your modnpcs.
            NPCID.Sets.TrailingMode[NPC.type] = 3;
            NPCID.Sets.TrailCacheLength[NPC.type] = 4;
            NPCID.Sets.DontDoHardmodeScaling[Type] = true;
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers()
            { // Influences how the NPC looks in the Bestiary
                Velocity = 0f // Draws the NPC in the bestiary as if its walking +1 tiles in the x direction
            };
            NPCID.Sets.BossBestiaryPriority.Add(Type);

            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.CantTakeLunchMoney[Type] = true;

            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffType<AridSandDebuff>()] = true;

        }
        public override void SetDefaults()
        {

            Main.npcFrameCount[NPC.type] = 17;

            NPC.width = 62;
            NPC.height = 100;

            NPC.aiStyle = -1;

            NPC.noGravity = true;
            NPC.damage = 40; //40/60/90

            NPC.defense = 15;
            NPC.lifeMax = 8000;

            NPC.gfxOffY = 0;
            
            NPC.HitSound = SoundID.NPCHit2;
            NPC.DeathSound = SoundID.NPCDeath24;
            NPC.knockBackResist = 0f;
            NPC.value = Item.buyPrice(0, 5, 0, 0);
            NPC.boss = true;
            if (!Main.dedServ) 
            {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Music/AridBossMusic"); //music
                //Music = MusicID.Boss5;
            }
            NPC.npcSlots = 10f;
            NPC.noTileCollide = true;
            //NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            // We can use AddRange instead of calling Add multiple times in order to add multiple items at once
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
				// Sets the spawning conditions of this NPC that is listed in the bestiary.
				BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.UndergroundDesert,

				// Sets the description of this NPC that is listed in the bestiary.
				new FlavorTextBestiaryInfoElement("A heavily withered set of ancient armour that was once buried in the depths of the desert, possessed by an unknown entity. " +
                "All those who try to slay it end up serving it for eternity. Legends say the remains of the former owner are still inside.")
            });
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            //10K Classic
            if (!Main.masterMode)
            {
                NPC.lifeMax = (int)(NPC.lifeMax * 0.75f * balance); //12K
            }
            else
            {
                NPC.lifeMax = (int)(NPC.lifeMax * 0.7f * balance); //16800
            }
            //30/45/66
            NPC.damage = (int)(NPC.damage * 0.75f);

            if (ModLoader.TryGetMod("CalamityMod", out Mod calamityMod))
            {
                if ((bool)calamityMod.Call("GetDifficultyActive", "death"))
                {
                    NPC.lifeMax = (int)(NPC.lifeMax * 1.5f);
                    NPC.damage = (int)(NPC.damage * 1.66f);
                }
                else if ((bool)calamityMod.Call("GetDifficultyActive", "revengeance"))
                {
                    NPC.lifeMax = (int)(NPC.lifeMax * 1.25f);
                    NPC.damage = (int)(NPC.damage * 1.33f);
                }
            }
        }
        //===============AI fields================
        //NPC.ai[0] = time until next attack
        //NPC.ai[1] = X postion
        //NPC.ai[2] = Y postion
        //NPC.ai[3] = Phase
        //NPC.localAI[0] = Shoottime
        //NPC.localAI[1] = death counter despawn
        //NPC.LocalAI[2 and 3] = (Attack dependant)
        //========================================
        int PhaseTimer
        {
            get => (int)NPC.ai[0];
            set => NPC.ai[0] = value;
        }
        float PositionX
        {
            get => NPC.ai[1];
            set => NPC.ai[1] = value;
        }
        float PositionY
        {
            get => NPC.ai[2];
            set => NPC.ai[2] = value;
        }
        int AttackPhase
        {
            get => (int)NPC.ai[3];
            set => NPC.ai[3] = value;
        }
        int ShootTimer
        {
            get => (int)NPC.localAI[0];
            set => NPC.localAI[0] = value;
        }
        int DespawnTimer
        {
            get => (int)NPC.localAI[1];
            set => NPC.localAI[1] = value;
        }
        int Rotation
        {
            get => (int)NPC.localAI[2];
            set => NPC.localAI[2] = value;
        }
        int Direction
        {
            get => (int)NPC.localAI[3];
            set => NPC.localAI[3] = value;
        }

        float speed = 10;
        float inertia = 40;
        float distanceToIdlePosition; //distance to movement positon
        float distance; //Distance to player

        bool halflife;//Half health

        bool animateattack; //Wheter the claws move

        int projdamage; //Damage of all projectiles
        int projcount; //Number of projs if applicable
        float projvelocity; //Velocity of projectiles
        float extravel; //extra velocity when far away
        public static int phase2HeadSlot = -1;
        bool deathani;
        int clamteadmg = 100;
        public override void Load()
        {
            // We want to give it a second boss head icon, so we register one
            string texture = BossHeadTexture + "_Phase2"; // Texture name
            phase2HeadSlot = Mod.AddBossHeadTexture(texture, -1); // -1 because we already have one registered via the [AutoloadBossHead] attribute, it would overwrite it otherwise
        }
        public override void BossHeadSlot(ref int index)
        {
            int slot = phase2HeadSlot;
            if (halflife && slot != -1)
            {
                // If the boss is in its second stage, display the other head icon instead
                index = slot;
            }
        }
        public override bool CheckDead() //For death animation
        {
            if (!deathani)
            {
                AttackPhase = 0;
                PhaseTimer = 0;
                ShootTimer = 0;//Reset all ai values

                NPC.damage = 0;
                NPC.life = 1;
                NPC.dontTakeDamage = true;
                NPC.netUpdate = true;
                deathani = true;
                return false;

            }
            return true;
        }
        public override void AI()
        {
            if (ModLoader.TryGetMod("CalamityMod", out Mod calamityMod))
            {
                if ((bool)calamityMod.Call("GetDifficultyActive", "death"))
                {
                    clamteadmg = 166; //1.66x
                }
                else if ((bool)calamityMod.Call("GetDifficultyActive", "revengeance"))
                {
                    clamteadmg = 133; //1.33x
                }
                else
                {
                    clamteadmg = 100; //1x
                }
            }
            if (Main.netMode != NetmodeID.Server)
            {
                // For visuals regarding NPC position, netOffset has to be concidered to make visuals align properly
                NPC.position += NPC.netOffset;
                NPC.position -= NPC.netOffset;
            }
           
            if (NPC.target < 0 || NPC.target == 255 || Main.player[NPC.target].dead || !Main.player[NPC.target].active)
            {
                NPC.TargetClosest();
            }

           
            //======================================================MOVEMENT==============================================================================================
            Player player = Main.player[NPC.target]; //Code to move towards player
            if (Main.getGoodWorld)
            {
                player.AddBuff(BuffID.WindPushed, 2);
                var dust = Dust.NewDustDirect(new Vector2(player.position.X, player.position.Y), player.width, player.height, 55, 0, 0);
                dust.scale = 0.75f;
                dust.noGravity = true;
            }
            if (!player.dead && !deathani)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 idlePosition = player.Center + new Vector2(PositionX, PositionY);
                    Vector2 vectorToIdlePosition = idlePosition - NPC.Center;
                    distanceToIdlePosition = vectorToIdlePosition.Length();

                    //speed is dependant on attack
                    if (distanceToIdlePosition > 10f)
                    {
                        vectorToIdlePosition.Normalize();
                        vectorToIdlePosition *= speed;
                    }
                    NPC.velocity = (NPC.velocity * (inertia - 1) + vectorToIdlePosition) / inertia;
                    NPC.netUpdate = true;
                }
                NPC.rotation = NPC.velocity.X / 50;
             
            }         

            if (AttackPhase == 0 || player.dead) //what way to face
            {
                if (NPC.velocity.X > 0.1f)
                {
                    NPC.spriteDirection = -1;
                }
                if (NPC.velocity.X < -0.1f)
                {
                    NPC.spriteDirection = 1;

                }
            }
            else
            {
                if (NPC.position.X >= player.position.X)
                {
                    NPC.spriteDirection = 1;
                }
                if (NPC.position.X < player.position.X)
                {
                    NPC.spriteDirection = -1;

                }
            }
            //====================================================================================================================================================
            distance = Vector2.Distance(player.Center, NPC.Center);

            if (distance > 10000 && AttackPhase != 0)// Despawn if too far away
            {
                NPC.active = false;
            }
      
            if (!halflife && NPC.life <= NPC.lifeMax * 0.6f) //at 60% life
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    PhaseTimer = 180;
                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0; 
                    Direction = 0; 

                    NPC.velocity *= 0;
                    AttackPhase = 0;
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.Server)//Drop some gore when changing phase
                {
                    int proj = Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X, NPC.Top.Y + 20), new Vector2(0, 0), ModContent.ProjectileType<Projectiles.ExplosionAridProj>(), 0, 0, Main.myPlayer);
                    Main.projectile[proj].scale = 1f;
                    SoundEngine.PlaySound(SoundID.Roar with { Volume = 1f, Pitch = 0.5f }, NPC.Center);
                    SoundEngine.PlaySound(SoundID.Item74, NPC.Center);

                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore5").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore6").Type, 1f);
                }
                halflife = true;
            }

            if (player.dead && !deathani)//When player is dead fly down
            {
                AttackPhase = 0;

                if (NPC.velocity.Y < 25)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        NPC.velocity.Y += 0.2f;
                        NPC.netUpdate = true;
                    }
                }

                NPC.EncourageDespawn(60);

                DespawnTimer++;
                if (DespawnTimer > 240)
                {
                    NPC.active = false;
                }
            }
            else
            {
                DespawnTimer = 0;
            }
            //________________________________________________________________________
            if (deathani) //DEATH ANIMATION=============================================================
            {
                NPC.dontTakeDamage = true;
                PhaseTimer++;
                NPC.frameCounter++;
                NPC.position.X += Main.rand.Next(-1, 2);
                NPC.position.Y += Main.rand.Next(-1, 2);

                NPC.rotation = NPC.velocity.X / 50;
                NPC.velocity *= 0.95f;
                if (PhaseTimer == 1)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        if (Main.netMode != NetmodeID.Server)
                        {
                            int goreIndex = Gore.NewGore(NPC.GetSource_Death(), new Vector2(NPC.position.X + (float)(NPC.width / 2) - 24f, NPC.position.Y + (float)(NPC.height / 2) - 24f), default(Vector2), Main.rand.Next(61, 64), 1f);
                            Main.gore[goreIndex].velocity.X = Main.gore[goreIndex].velocity.X + 1f;
                            Main.gore[goreIndex].velocity.Y = Main.gore[goreIndex].velocity.Y + 1f;
                            goreIndex = Gore.NewGore(NPC.GetSource_Death(), new Vector2(NPC.position.X + (float)(NPC.width / 2) - 24f, NPC.position.Y + (float)(NPC.height / 2) - 24f), default(Vector2), Main.rand.Next(61, 64), 1f);
                            Main.gore[goreIndex].velocity.X = Main.gore[goreIndex].velocity.X - 1f;
                            Main.gore[goreIndex].velocity.Y = Main.gore[goreIndex].velocity.Y + 1f;
                            goreIndex = Gore.NewGore(NPC.GetSource_Death(), new Vector2(NPC.position.X + (float)(NPC.width / 2) - 24f, NPC.position.Y + (float)(NPC.height / 2) - 24f), default(Vector2), Main.rand.Next(61, 64), 1f);
                            Main.gore[goreIndex].velocity.X = Main.gore[goreIndex].velocity.X + 1f;
                            Main.gore[goreIndex].velocity.Y = Main.gore[goreIndex].velocity.Y - 1f;
                            goreIndex = Gore.NewGore(NPC.GetSource_Death(), new Vector2(NPC.position.X + (float)(NPC.width / 2) - 24f, NPC.position.Y + (float)(NPC.height / 2) - 24f), default(Vector2), Main.rand.Next(61, 64), 1f);
                            Main.gore[goreIndex].velocity.X = Main.gore[goreIndex].velocity.X - 1f;
                            Main.gore[goreIndex].velocity.Y = Main.gore[goreIndex].velocity.Y - 1f;
                        }
                        SoundEngine.PlaySound(SoundID.NPCDeath6 with { Volume = 1f, Pitch = 0f }, NPC.Center);

                    }
                }
                if (PhaseTimer % 12 == 0)
                {
                    int xprojpos = Main.rand.Next(-25, 25);
                    int yprojpos = Main.rand.Next(-40, 40);

                    int ProjID = Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + xprojpos, NPC.Center.Y + yprojpos), new Vector2(0, 0), ModContent.ProjectileType<Projectiles.ExplosionAridProj>(), 0, 0, Main.myPlayer);
                    Main.projectile[ProjID].scale = 0.6f;

                    for (int i = 0; i < 10; i++)
                    {
                        float speedY = -3f;

                        Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                        int dust2 = Dust.NewDust(new Vector2(NPC.Center.X + xprojpos, NPC.Center.Y + yprojpos), 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                        Main.dust[dust2].noGravity = true;
                    }

                    Vector2 perturbedSpeed = new Vector2(0, 3).RotatedByRandom(MathHelper.ToRadians(360));

                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.75f, MaxInstances = -1, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew }, NPC.Center);

                }
                if (PhaseTimer >= 180)
                {
                    NPC.life = 0;
                    NPC.HitEffect(0, 0);
                    NPC.checkDead();
                }
            }
            //dusts
            if (!halflife)
            {
                if (Main.rand.Next(5) == 0)
                {
                    var dust = Dust.NewDustDirect(new Vector2(NPC.Center.X - 25, NPC.Bottom.Y - 10), 50, 20, 55, 0, 2);
                    dust.scale = 0.75f;
                    var dust2 = Dust.NewDustDirect(new Vector2(NPC.Center.X - 25, NPC.Bottom.Y - 60), 50, 20, 138, 0, 2);
                    dust2.scale = 0.75f;

                }
            }
            else
            {
                if (Main.rand.Next(3) == 0 )
                {
                    var dust = Dust.NewDustDirect(new Vector2(NPC.Center.X - 25, NPC.Bottom.Y - 10), 50, 20, 55, 0, 2);
                    dust.scale = 0.75f;
                    var dust2 = Dust.NewDustDirect(new Vector2(NPC.Center.X - 25, NPC.Bottom.Y - 60), 50, 20, 138, 0, 2);
                    dust2.scale = 0.75f;
                }
            }

            if (!player.dead && !deathani)//begin AI
            {
                if (AttackPhase == 0) //No attacks when first summoned
                {

                    PositionX = 0;
                    PositionY = -150;
                    if (distanceToIdlePosition > 300f)
                    {
                        // Speed up the boss if it's away from the player
                        speed = 14f;
                        inertia = 25f;
                    }
                    else
                    {
                        // Slow down the boss if closer to the player
                        speed = 8f;
                        inertia = 40f;
                    }
                    if (NPC.velocity.X > 0.1f)
                    {
                        NPC.spriteDirection = -1;
                    }
                    if (NPC.velocity.X < -0.1f)
                    {
                        NPC.spriteDirection = 1;

                    }

                    PhaseTimer++;  //count to first attack               
                    if (PhaseTimer >= 300 && Main.netMode != NetmodeID.MultiplayerClient) //Change to first attack
                    {
                        AttackPhase++;

                        PhaseTimer = 0;
                        NPC.netUpdate = true;
                    }
                }

                Attacks(player); //All attacks are in this hook

                if (AttackPhase >= 7) //go back to first attack if value somehow goes over 7
                {
                    AttackPhase = 1;
                }
            }          

            //DEBUG
           /*var dustt = Dust.NewDustDirect(new Vector2(player.Center.X + PositionX, player.Center.Y + PositionY), 0, 0, 138);
            dustt.velocity *= 0;
            dustt.noGravity = true;*/
        }
        private void Attacks(Player player)//___________________________________________________________________________________________________________________________________________________
        {
            float distance = Vector2.Distance(player.Center, NPC.Center);
            if (distance >= 500) //extra projectile velcoity if too far away
            {
                extravel = (distance - 500) / 50; // add 1 velocity for ever 50 pixels away over 500
                if (extravel > 10)
                    extravel = 10;
            }
            else
            {
                extravel = 0;
            }
            if (AttackPhase == 1) //Attack 1, sweep over player firing sandblasts, only explode below half life
            {
                //Direction = Side;

                NPC.dontTakeDamage = false;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (!Main.expertMode)
                    {
                        NPC.damage = (40 * clamteadmg) / 100;
                    }
                    if (Main.expertMode && !Main.masterMode)
                    {
                        NPC.damage = (60 * clamteadmg) / 100;
                    }
                    if (Main.masterMode)
                    {
                        NPC.damage = (90 * clamteadmg) / 100;
                    }            
                    NPC.netUpdate = true;
                }

                PhaseTimer++;
               
                if (PhaseTimer == 1)//Xpos
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        if (NPC.position.X > player.position.X)
                        {
                            PositionX = -300;

                            Direction = 1; //Move to right;
                        }
                        else
                        {
                            PositionX = 300;

                            Direction = 0; //Move to left;
                        }
                        NPC.netUpdate = true;
                    }
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (Direction == 1)//Move depending on picked side
                    {
                        PositionX -= 3;

                        if (PositionX <= -300)
                        {
                            Direction = 0; //Move to left;
                        }
                    }
                    else
                    {
                        PositionX += 3;
                        if (PositionX >= 300)
                        {
                            Direction = 1; //Move to right;
                        }
                    }
                    PositionY = -300;
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (distanceToIdlePosition > 300f)
                    {
                        // Speed up the boss if it's away from the player
                        speed = 13f;
                        inertia = 25f;
                    }
                    else
                    {
                        // Slow down the boss if closer to the player
                        speed = 7f;
                        inertia = 40f;
                    }
                    NPC.netUpdate = true;
                }
                if (Main.masterMode) //Projectile changes
                {
                    projdamage = (14 * clamteadmg) / 100; //84 on master
                    projvelocity = 11f;
                    projcount = 3;

                }
                else if (Main.expertMode && !Main.masterMode)
                {
                    projdamage = (15 * clamteadmg) / 100; // 60 On expert
                    projvelocity = 10f;
                    projcount = 2;
                }
                else
                {
                    projdamage = (20 * clamteadmg) / 100; // 40 on normal
                    projvelocity = 9f;
                    projcount = 1;
                }

                ShootTimer++;
                if (ShootTimer > 55 || (halflife && ShootTimer > 30)) //telegraphing
                {
                    float speedY = -3f;
                    Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));
                    int dust = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X + NPC.velocity.X, dustspeed.Y + NPC.velocity.Y, 100, default, 1f);
                    Main.dust[dust].noGravity = true;

                    Vector2 dustvelocity = Vector2.Normalize(new Vector2(player.Center.X + (player.velocity.X * 15), player.Center.Y + (player.velocity.X * 15)) - new Vector2(NPC.Center.X, NPC.Center.Y)) * projvelocity;
                    int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustvelocity.X + NPC.velocity.X, dustvelocity.Y + NPC.velocity.Y, 100, default, 1f);
                    Main.dust[dust2].noGravity = true;
                }
                if (ShootTimer > 75 || (halflife && ShootTimer > 50))
                {
                    animateattack = true;
                    SoundEngine.PlaySound(SoundID.Item20 with { Volume = 1.5f, Pitch = 00f }, NPC.Center);

                    for (int i = 0; i < 50; i++)
                    {
                        float speedY = -3f;

                        Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                        int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                        Main.dust[dust2].noGravity = true;
                    }

                    for (int i = 0; i < projcount; i++)
                    {
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Vector2 velocity = Vector2.Normalize(new Vector2(player.Center.X + (player.velocity.X * 15), player.Center.Y + (player.velocity.X * 15)) - new Vector2(NPC.Center.X, NPC.Center.Y)) * (projvelocity + extravel); //slight predictive 
                            Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedByRandom(MathHelper.ToRadians(10));
                            if (!halflife)
                            {

                                Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + 10 * NPC.direction, NPC.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
                                    ModContent.ProjectileType<NPCs.NPCProjs.AridBossSandProj>(), projdamage, 1, Main.myPlayer, 0, 0);
                            }

                            else if (halflife)
                            {

                                Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + 10 * NPC.direction, NPC.Center.Y), new Vector2(perturbedSpeed.X * 1.1f, perturbedSpeed.Y * 1.1f),
                                    ModContent.ProjectileType<NPCs.NPCProjs.AridBossSandProj>(), projdamage, 1, Main.myPlayer, 0, 1);
                            }
                        }
                    }
                    ShootTimer = 0;
                }

                if (PhaseTimer > (600 + Main.rand.Next(300)) && Main.netMode != NetmodeID.MultiplayerClient)
                //Change to next attack
                {
                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;


                    AttackPhase++;
                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }
            }
        
            //________________________________________________________________________________________________________________________
            if (AttackPhase == 2)//attack 2, fly next to play and throw out knives, faster firing below half health
            {
                PhaseTimer++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    PositionY = -100; //Ypos
                    NPC.netUpdate = true;
                }
                if (PhaseTimer == 1)//Xpos
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        if (NPC.position.X > player.position.X)
                        {
                            PositionX = 450;                        
                        }
                        else
                        {
                            PositionX = -450;
                        }
                        NPC.netUpdate = true;
                    }
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (distanceToIdlePosition > 300f)
                    {
                        // Speed up the boss if it's away from the player
                        speed = 13f;
                        inertia = 25f;
                    }
                    else
                    {
                        // Slow down the boss if closer to the player
                        speed = 7f;
                        inertia = 40f;
                    }
                    NPC.netUpdate = true;
                }
                if (Main.masterMode) //Projectile changes
                {
                    projdamage = (12 * clamteadmg) / 100; //72 on master
                    projvelocity = 12f;
                    projcount = 5;

                }
                else if(Main.expertMode && !Main.masterMode)
                {
                    projdamage = (13 * clamteadmg) / 100; // 52 On expert
                    projvelocity = 11f;
                    projcount = 4;

                }
                else
                {
                    projdamage = (16 * clamteadmg) / 100; // 32 on normal
                    projvelocity = 10f;
                    projcount = 3;
                }
                if (PhaseTimer > 90)
                {
                    ShootTimer++;
                    if (ShootTimer > 55 || (halflife && ShootTimer > 30))
                    {
                        float speedY = -3f;
                        Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));
                        int dust = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X + NPC.velocity.X, dustspeed.Y +NPC.velocity.Y, 100, default, 1f);
                        Main.dust[dust].noGravity = true;

                        Vector2 dustvelocity = Vector2.Normalize(new Vector2(player.Center.X, player.Center.Y) - new Vector2(NPC.Center.X, NPC.Center.Y)) * projvelocity; 
                        Vector2 perturbeddustSpeed = new Vector2(dustvelocity.X, dustvelocity.Y).RotatedByRandom(MathHelper.ToRadians(20));
                        int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, perturbeddustSpeed.X + NPC.velocity.X, perturbeddustSpeed.Y + NPC.velocity.Y, 100, default, 1f);
                        Main.dust[dust2].noGravity = true;
                    }

                    if (ShootTimer > 75 || (halflife && ShootTimer > 50))
                    {
                        animateattack = true;
                        SoundEngine.PlaySound(SoundID.Item17 with { Volume = 1f, Pitch = 0f }, NPC.Center);
                        for (int i = 0; i < 50; i++)
                        {
                            float speedY = -3f;

                            Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                            int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                            Main.dust[dust2].noGravity = true;
                        }

                        float numberProjectiles = projcount + Main.rand.Next(2);
                        float rotation = MathHelper.ToRadians(40);

                        Vector2 velocity = Vector2.Normalize(new Vector2(player.Center.X, player.Center.Y - 50) - new Vector2(NPC.Center.X, NPC.Center.Y)) * (projvelocity + extravel);
                        for (int i = 0; i < numberProjectiles; i++)
                        {
                            if (Main.netMode != NetmodeID.MultiplayerClient)
                            {
                                Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedBy(MathHelper.Lerp(-rotation, rotation, i / (numberProjectiles - 1)));

                                Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X - 10 * NPC.direction, NPC.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
                                ModContent.ProjectileType<NPCs.NPCProjs.AridBossShardProj>(), projdamage, 1);
                            }
                        }
                        ShootTimer = 0;
                    }
                }

                if (PhaseTimer > (450 + Main.rand.Next(150)) && Main.netMode != NetmodeID.MultiplayerClient)
                //Change to next attack
                {
                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;

                    AttackPhase++;
                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }

            }
            //________________________________________________________________________________________________________________________
            if (AttackPhase == 3)//attack 3, fly near player with flame thrower (Half life only)
            {
                if (!halflife)
                {
                    AttackPhase++;
                }
                PhaseTimer++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    PositionX = 0; //Xpos
                    PositionY = 0; //Ypos
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (PhaseTimer <= 60)
                    {
                        speed = 0f;
                        inertia = 10f;
                    }
                    else
                    {

                        speed = 14f;
                        inertia = 70f;

                    }
                    NPC.netUpdate = true;
                }
                if (Main.masterMode) //Projectile changes
                {
                    projdamage = (10 * clamteadmg) / 100; //60 on master
                    projvelocity = 4.5f;

                }
                else if(Main.expertMode && !Main.masterMode)
                {
                    projdamage = (12 * clamteadmg) / 100; // 48 On expert
                    projvelocity = 3.5f;

                }
                else
                {
                    projdamage = (15 * clamteadmg) / 100; // 30 on normal
                    projvelocity = 2.5f;

                }
                if (PhaseTimer < 90)
                {
                    float speedY = -6f;

                    Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                    int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                    Main.dust[dust2].noGravity = true;
                }
                if (PhaseTimer >= 90)
                {
                    ShootTimer++;

                    if (ShootTimer > 5)
                    {
                        animateattack = true;
                        SoundEngine.PlaySound(SoundID.Item13 with { Volume = 1f, Pitch = 0f }, NPC.Center);

                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {

                            Vector2 velocity = Vector2.Normalize(new Vector2(player.Center.X, player.Center.Y) - new Vector2(NPC.Center.X, NPC.Center.Y)) * projvelocity;

                            Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedByRandom(MathHelper.ToRadians(10));

                            Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + 10 * NPC.direction, NPC.Center.Y), new Vector2(perturbedSpeed.X + NPC.velocity.X / 2, perturbedSpeed.Y + NPC.velocity.Y / 2),
                                ModContent.ProjectileType<NPCs.NPCProjs.AridBossFlameProj>(), projdamage, 1);

                        }
                        ShootTimer = 0;
                    }
                }

                if (PhaseTimer > (360) && Main.netMode != NetmodeID.MultiplayerClient)
                //Change to next attack
                {
                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;


                    AttackPhase++;
                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }

            }
            //________________________________________________________________________________________________________________________
            if (AttackPhase == 4)//attack 4, summon minions
            {           
                 PhaseTimer++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    PositionX = 0; //Xpos
                    PositionY = 0; //Ypos
                    NPC.netUpdate = true;
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    speed = 0f;
                    inertia = 40f;
                    NPC.netUpdate = true;
                }
                NPC.velocity *= 0.95f;
                if (Main.masterMode) //Projectile changes
                {
                    projcount = 4;

                }
                else if(Main.expertMode && !Main.masterMode) 
                {
                    projcount = 3;
                }
                else
                {
                    projcount = 2;
                }
                if (PhaseTimer <= 90)
                {
                    float speedY = -6f;

                    Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                    int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                    Main.dust[dust2].noGravity = true;
                }

                if (PhaseTimer == 60)
                {
                    animateattack = true;
                    SoundEngine.PlaySound(SoundID.NPCDeath6 with { Volume = 1f, Pitch = 0.2f }, NPC.Center);
                    for (int i = 0; i < 100; i++)
                    {
                        float speedY = -6f;

                        Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                        int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                        Main.dust[dust2].noGravity = true;
                    }

                    int type = ModContent.NPCType<AridBossMinion>();


                    SoundEngine.PlaySound(SoundID.Item8, NPC.Center);

                    for (int i = 0; i < projcount; i++)
                    {
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            NPC.NewNPC(NPC.GetSource_FromAI(), (int)Math.Round(NPC.Center.X + Main.rand.Next(-150, 150)), (int)Math.Round(NPC.Center.Y + Main.rand.Next(-150, 150)), type);
                        }
                    }
                }

                if (PhaseTimer > (90) && Main.netMode != NetmodeID.MultiplayerClient)
                //Change to next attack
                {
                    SoundEngine.PlaySound(SoundID.Item45 with { Volume = 1f, Pitch = 0.25f }, NPC.Center);

                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;

                    AttackPhase++;
                    

                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }

            }
            //_______________________________________________
            if (AttackPhase == 5)//attack 5, orbit player until minions are defeated, fires sand blasts below half health
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (Direction == 0)//Loop round once then switc direction
                    {
                        Rotation++;//rotation

                        if (Rotation >= 550)
                        {
                            Direction = 1; //Rotate anti clockwise;
                        }
                    }
                    else
                    {
                        Rotation--;//rotation
                        if (Rotation <= 0)
                        {
                            Direction = 0; //Rotate clockwise;
                        }
                    }
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    double deg = (Rotation);
                    double rad = deg * (Math.PI / 180);
                    double dist = 400; //Distance away from the player

                    //position

                    PositionX = (int)(Math.Cos(rad) * dist);
                    PositionY = (int)(Math.Sin(rad) * dist);
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (distanceToIdlePosition > 250f)
                    {
                        // Speed up the boss if it's away from the player
                        speed = 12f;
                        inertia = 25f;
                    }
                    else
                    {
                        // Slow down the boss if closer to the player
                        speed = 6.5f;
                        inertia = 40f;
                    }
                    NPC.netUpdate = true;
                }

                NPC.dontTakeDamage = true;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    NPC.damage = 0;
                    NPC.netUpdate = true;
                }

                if (Main.masterMode) //Projectile changes
                {
                    projdamage = (16 * clamteadmg) / 100; //96 on master
                    projvelocity = 13f;
                }
                else if (Main.expertMode && !Main.masterMode)
                {
                    projdamage = (18 * clamteadmg) / 100; // 72 On expert
                    projvelocity = 11f;
                }
                else
                {
                    projdamage = (25 * clamteadmg) / 100; // 50 on normal
                    projvelocity = 9f;
                }
                if (halflife) //fire sand below half life
                {
                    if (distance > 200) // no firing if near player
                    {
                        ShootTimer++;
                        if (ShootTimer > 50) //telegraphing
                        {
                            float speedY = -3f;
                            Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));
                            int dust = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X + NPC.velocity.X, dustspeed.Y + NPC.velocity.Y, 100, default, 1f);
                            Main.dust[dust].noGravity = true;

                            Vector2 dustvelocity = Vector2.Normalize(new Vector2(player.Center.X, player.Center.Y) - new Vector2(NPC.Center.X, NPC.Center.Y)) * projvelocity;
                            int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustvelocity.X + NPC.velocity.X, dustvelocity.Y + NPC.velocity.Y, 100, default, 1f);
                            Main.dust[dust2].noGravity = true;
                        }
                        if (ShootTimer > 75)
                        {
                            animateattack = true;
                            SoundEngine.PlaySound(SoundID.Item20 with { Volume = 1f, Pitch = 0.5f }, NPC.Center);
                            for (int i = 0; i < 50; i++)
                            {
                                float speedY = -3f;

                                Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                                int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                                Main.dust[dust2].noGravity = true;
                            }
                            if (Main.netMode != NetmodeID.MultiplayerClient)
                            {

                                Vector2 velocity = Vector2.Normalize(new Vector2(player.Center.X, player.Center.Y) - new Vector2(NPC.Center.X, NPC.Center.Y)) * (projvelocity + extravel);
                                Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedByRandom(MathHelper.ToRadians(0));

                                Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + 10 * NPC.direction, NPC.Center.Y), new Vector2(perturbedSpeed.X, perturbedSpeed.Y),
                                    ModContent.ProjectileType<NPCs.NPCProjs.AridBossSandProj>(), projdamage, 0);

                            }
                            ShootTimer = 0;
                        }
                    }
                }
               
                /*for (int i = 0; i < 8; i++) //shield visual, now uses glowing pulse effect
                {
                    double deg2 = Main.rand.Next(0, 360); //The degrees
                    double rad2 = deg2 * (Math.PI / 180); //Convert degrees to radians
                    double dist2 = 60; //Distance away from the NPC
                    float dustx = NPC.Center.X - (int)(Math.Cos(rad2) * dist2);
                    float dusty = NPC.Center.Y - (int)(Math.Sin(rad2) * dist2);
                    //if (Collision.CanHitLine(new Vector2(dustx, dusty), 0, 0, NPC.position, NPC.width, NPC.height))//no dust unless line of sight

                    var dust2 = Dust.NewDustDirect(new Vector2(dustx, dusty), 1, 1, 138, 0, 0);
                    dust2.noGravity = true;
                    dust2.scale = 0.75f;
                    dust2.velocity *= 0;
                    dust2.fadeIn = 0.5f;

                    Vector2 velocity = Vector2.Normalize(new Vector2(NPC.Center.X, NPC.Center.Y) - new Vector2(dustx, dusty)) * 10; //slight predictive 
                    var dust3 = Dust.NewDustDirect(new Vector2(dustx, dusty), 1, 1, 138, velocity.X, velocity.Y);
                    dust3.noGravity = true;
                    dust3.scale = 0.5f;
                    dust3.velocity *= 0.5f;
                }*/

                if (NPC.CountNPCS(ModContent.NPCType<AridBossMinion>()) == 0) // 60 seconds after last minion killed next attack
                {
                    PhaseTimer++;
                }
                if (PhaseTimer >= 60 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SoundEngine.PlaySound(SoundID.Item45 with { Volume = 1f, Pitch = -0.3f }, NPC.Center);

                    NPC.dontTakeDamage = false;

                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;

                    AttackPhase++;

                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }
            }
            //______________________________________
            if (AttackPhase == 6) //attack 6, summon dust above player that falls down, halflife only
            {
                NPC.dontTakeDamage = false;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (!Main.expertMode)
                    {
                        NPC.damage = (40 * clamteadmg) / 100;
                    }
                    if (Main.expertMode && !Main.masterMode)
                    {
                        NPC.damage = (60 * clamteadmg) / 100;
                    }
                    if (Main.masterMode)
                    {
                        NPC.damage = (90 * clamteadmg) / 100;
                    }
                    NPC.netUpdate = true;
                }
                if (!halflife)
                {
                    AttackPhase = 1;
                }
                PhaseTimer++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    PositionX = 0; //Xpos
                    PositionY = -300; //Ypos
                    NPC.netUpdate = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    if (distanceToIdlePosition > 300f)
                    {
                        // Speed up the boss if it's away from the player
                        speed = 15f;
                        inertia = 25f;
                    }
                    else
                    {
                        // Slow down the boss if closer to the player
                        speed = 8f;
                        inertia = 40f;
                    }
                    NPC.netUpdate = true;
                }

                if (Main.masterMode) //Projectile changes
                {
                    projdamage = (16 * clamteadmg) / 100; //96 on master
                    projvelocity = 14f;
                    projcount = 4;

                }
                else if (Main.expertMode && !Main.masterMode)
                {
                    projdamage = (18 * clamteadmg) / 100; // 72 On expert
                    projvelocity = 13f;
                    projcount = 3;
                }
                else
                {
                    projdamage = (25 * clamteadmg) / 100; // 50 on normal
                    projvelocity = 12f;
                    projcount = 2;

                }
                if (PhaseTimer > 120 && PhaseTimer <= 600)
                {
                    ShootTimer++;
                    if (ShootTimer > 20) //telegraphing
                    {
                        float speedY = -3f;
                        Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));
                        int dust = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X + NPC.velocity.X, dustspeed.Y + NPC.velocity.Y, 100, default, 1f);
                        Main.dust[dust].noGravity = true;

                        int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, 0 + NPC.velocity.X, projvelocity + NPC.velocity.Y, 100, default, 1f);
                        Main.dust[dust2].noGravity = true;
                    }
                    if (ShootTimer > 50)
                    {
                        animateattack = true;
                        SoundEngine.PlaySound(SoundID.Item20 with { Volume = 1.5f, Pitch = 00f }, NPC.Center);
                        for (int i = 0; i < 50; i++)
                        {
                            float speedY = -3f;

                            Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                            int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1f);
                            Main.dust[dust2].noGravity = true;
                        }

                        for (int i = 0; i < projcount; i++)
                        {
                            if (Main.netMode != NetmodeID.MultiplayerClient)
                            {
                                int projid = Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(player.Center.X + Main.rand.Next(-350, 350), player.Center.Y - 600), new Vector2(0, projvelocity + extravel),
                                ModContent.ProjectileType<NPCs.NPCProjs.AridBossSandProj>(), projdamage, 1, Main.myPlayer, 0, 2);
                                Main.projectile[projid].timeLeft = 120;
                            }
                        }
                        int projid2 = Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(player.Center.X, player.Center.Y - 600), new Vector2(0, projvelocity + extravel),
                              ModContent.ProjectileType<NPCs.NPCProjs.AridBossSandProj>(), projdamage, 1, Main.myPlayer, 0, 2);
                        Main.projectile[projid2].timeLeft = 120;

                        ShootTimer = 0;
                    }
                }
                if (PhaseTimer > (700) && Main.netMode != NetmodeID.MultiplayerClient)
                //Change to next attack
                {
                    ShootTimer = 0;//Reset all ai values
                    Rotation = 0;
                    Direction = 0;

                    //AttackPhase++;
                    AttackPhase = 1;

                    PhaseTimer = 0;
                    NPC.netUpdate = true;
                }
            }
        }

        int npcframe = 0;
        public override void FindFrame(int frameHeight)//Animations
        {
            NPC.frame.Y = npcframe * frameHeight;
            //NPC.spriteDirection = NPC.direction;
            NPC.frameCounter++;
            if (!halflife && !deathani) //above half health
            {
                if (!animateattack)
                {                 
                    if (NPC.frameCounter > 6)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe >= 4) //Cycles through frames 0-3 for non attacking
                    {
                        npcframe = 0;
                    }
                }
                if (animateattack)
                {
                    if (NPC.frameCounter > 6)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe <= 3) //Cycles through frames 4-7 for attacking
                    {
                        npcframe = 4;
                    }
                    if  (npcframe >= 7)
                    {
                        animateattack = false;
                        npcframe = 0;

                    }
                }
            }          
            if (halflife && !deathani)
            {
                if (!animateattack)
                {
                    if (NPC.frameCounter > 6)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe <= 7 || npcframe >= 12) //Cycles through frames 8-11 on last phase
                    {
                        npcframe = 8;
                    }
                }
                if (animateattack)
                {
                    if (NPC.frameCounter > 6)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe <= 11) //Cycles through frames 12-15 for attacking
                    {
                        npcframe = 12;
                    }
                    if (npcframe >= 16)
                    {
                        animateattack = false;
                        npcframe = 8;

                    }
                }
            }
            if (deathani)
            {
                npcframe = 16;
            }



        }
        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.HealingPotion;
        }
        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {

        }
        public override void HitEffect(NPC.HitInfo hit)
        {
           
            for (int i = 0; i < 6; i++)
            {
                float speedY = -3f;

                Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                int dust2 = Dust.NewDust(new Vector2(NPC.position.X, NPC.position.Y), NPC.width, NPC.height, 138, dustspeed.X, dustspeed.Y, 100, default, 1f);
                Main.dust[dust2].noGravity = true;
            }
            if (NPC.life <= 0 && deathani)          //this make so when the npc has 0 life(dead) he will spawn this
            {
                NPC.velocity *= 0.5f;
                int proj = Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X, NPC.Center.Y), new Vector2(0, 0), ModContent.ProjectileType<Projectiles.ExplosionAridProj>(), 0, 0, Main.myPlayer);
                Main.projectile[proj].scale = 1.75f;
                if (Main.netMode != NetmodeID.Server)
                {
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore1").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore2").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore3").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore4").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore4").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore4").Type, 1f);
                    Gore.NewGore(NPC.GetSource_Death(), NPC.Center, NPC.velocity, Mod.Find<ModGore>("AridBossGore4").Type, 1f);

                }
                for (int i = 0; i < 150; i++)
                {

                    var dust = Dust.NewDustDirect(new Vector2(NPC.position.X, NPC.position.Y), NPC.width, NPC.height, 138);
                    dust.velocity *= 2;
                }
                for (int i = 0; i < 150; i++)
                {
                    float speedY = -12f;

                    Vector2 dustspeed = new Vector2(0, speedY).RotatedByRandom(MathHelper.ToRadians(360));

                    int dust2 = Dust.NewDust(NPC.Center, 0, 0, 55, dustspeed.X, dustspeed.Y, 100, default, 1.5f);
                    Main.dust[dust2].noGravity = true;
                }
            }
        }
        public override void OnKill()
        {
            if (!StormWorld.aridBossDown && GetInstance<ConfigurationsGlobal>().AFGacha)
                Item.NewItem(new EntitySource_Loot(null), new Vector2(NPC.Center.X, NPC.Center.Y), new Vector2(0, 0), ModContent.ItemType<PainCoin>(), 200);

            /*if (StormWorld.airdBossDown == false)
            {
                StormWorld.aridBossDown = true;
            }*/
            NPC.SetEventFlagCleared(ref StormWorld.aridBossDown, -1); //set boss downed      
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            LeadingConditionRule notExpert = new LeadingConditionRule(new Conditions.NotExpert());

            //boss trophy
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Items.BossTrophy.AridBossTrophy>(), 10));

            //mask and weapons on normal mode
            notExpert.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Items.Vanitysets.BossMaskAridBoss>(), 7));

            notExpert.OnSuccess(ItemDropRule.OneFromOptions(1, ModContent.ItemType<AncientKnives>(), ModContent.ItemType<AncientFlame>(), ModContent.ItemType<AncientStaff>(), ModContent.ItemType<AncientMinion>()));
            notExpert.OnSuccess(ItemDropRule.OneFromOptions(1, ModContent.ItemType<Items.Armour.AridBMask>(), ModContent.ItemType<Items.Armour.AridChestplate>(), ModContent.ItemType<Items.Armour.AridGreaves>()));

            //expert and master loot
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Items.BossTrophy.AridBossBag>()));
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<Items.BossTrophy.AridBossRelic>()));
            npcLoot.Add(ItemDropRule.MasterModeDropOnAllPlayers(ModContent.ItemType<Items.Pets.AridBossPetItem>(), 4));

            npcLoot.Add(notExpert);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) //Trial
        {
            if (!Main.dedServ)
            {
                Texture2D texture = (Texture2D)Mod.Assets.Request<Texture2D>("NPCs/Boss/AridBoss");

                for (int k = 0; k < NPC.oldPos.Length; k++)
                {
                    Vector2 drawPos = (NPC.oldPos[k] - Main.screenPosition) + NPC.frame.Size() / 2f + new Vector2(0, -10);
                    Color color = NPC.GetAlpha(drawColor) * ((NPC.oldPos.Length - k) / (float)NPC.oldPos.Length);
                    Main.EntitySpriteDraw(texture, drawPos, NPC.frame, color, NPC.rotation, NPC.frame.Size() / 2f, NPC.scale, NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
                float speen1 = 9f + 3f * (float)Math.Cos((float)Math.PI * 2f * Main.GlobalTimeWrappedHourly);
                Vector2 spinningpoint5 = Vector2.UnitX * speen1;

                Color color2 = Color.Orange * (speen1 / 12f) * 0.8f;
                color2.A /= 3;
                if (NPC.dontTakeDamage && !deathani) //shield visual
                {
                    for (float speen2 = 0f; speen2 < (float)Math.PI * 2f; speen2 += (float)Math.PI / 2f)
                    {
                        Vector2 finalpos = NPC.position + new Vector2(0, 30) + spinningpoint5.RotatedBy(speen2);
                        spriteBatch.Draw(texture, new Vector2(finalpos.X - screenPos.X + (float)(NPC.width / 2) * NPC.scale, finalpos.Y - screenPos.Y + (float)NPC.height * NPC.scale / Main.npcFrameCount[NPC.type] + 4f * NPC.scale + 6), NPC.frame, color2, NPC.rotation, NPC.frame.Size() / 2f, NPC.scale, NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                    }
                }
                
            }
            return true;
        }
        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Lighting.AddLight(NPC.Center, Color.Orange.ToVector3() * 0.5f);

            Texture2D texture = (Texture2D)Mod.Assets.Request<Texture2D>("NPCs/Boss/AridBoss_Glow");
            Vector2 drawPos = new Vector2(0, -2) + NPC.Center - Main.screenPosition;

            spriteBatch.Draw(texture, drawPos, NPC.frame, Color.White, NPC.rotation, NPC.frame.Size() / 2f, NPC.scale, NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);

        }
     
        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position)
        {
            position += new Vector2(0, 0); //Moves healthbar down a little
            return true;
        }
    }
}