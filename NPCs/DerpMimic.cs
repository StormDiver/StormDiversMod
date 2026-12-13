using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using StormDiversMod.Common;
using StormDiversMod.NPCs.Banners;
using StormDiversMod.Projectiles;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Creative;
using Terraria.GameContent.Drawing;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace StormDiversMod.NPCs
{
    public class DerpMimic : ModNPC
    {
        public override void SetStaticDefaults()
        {
            //DisplayName.SetDefault("Perfectly Normal Derpling");
            Main.npcFrameCount[NPC.type] = 12;
            NPCID.Sets.CantTakeLunchMoney[NPC.type] = true;
            NPCID.Sets.NPCBestiaryDrawModifiers bestiaryData = new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                //Hide = true // Hides this NPC from the bestiary
                Velocity = 0f // Draws the NPC in the bestiary as if its walking +1 tiles in the x direction
            };
                 NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, bestiaryData);
            NPCID.Sets.TrailingMode[NPC.type] = 0;
            NPCID.Sets.TrailCacheLength[NPC.type] = 8;
            //NPCID.Sets.ShimmerImmunity[NPC.type] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Shimmer] = true;
            NPCID.Sets.CanHitPastShimmer[NPC.type] = true;
            NPCID.Sets.CantTakeLunchMoney[NPC.type] = true;

            /*NPCDebuffImmunityData debuffData = new()
            {
                ImmuneToAllBuffsThatAreNotWhips = true,
                //ImmuneToWhips = true
            };*/
            NPCID.Sets.ImmuneToRegularBuffs[NPC.type] = true;
        }
        public override void SetDefaults()
        {
            NPC.width = 30;
            NPC.height = 80;
            NPC.aiStyle = 0; 
            //aiType = NPCID.VortexSoldier;

            NPC.damage = 666;
            NPC.defense = 666;
            NPC.lifeMax = 666;
            NPC.noGravity = false;

            NPC.HitSound = SoundID.NPCHit6;
            NPC.DeathSound = SoundID.NPCDeath8;
            NPC.knockBackResist = 0f;
            Item.buyPrice(0, 0, 0, 0);
            NPC.gfxOffY = -2;
            NPC.shimmerMovementSpeed = 1;
            NPC.waterMovementSpeed = 1;
            NPC.lavaMovementSpeed = 1;
            NPC.honeyMovementSpeed = 1;
            NPC.lavaImmune = true;
            NPC.despawnEncouraged = false;            
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            // We can use AddRange instead of calling Add multiple times in order to add multiple items at once
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
				// Sets the spawning conditions of this NPC that is listed in the bestiary.
				BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Visuals.Rain,

				// Sets the description of this NPC that is listed in the bestiary.
				new FlavorTextBestiaryInfoElement("A perfectly normal Derpling, nothing strange about it at all, you have nothing to worry ab-\nRUN!")
            });
        }
        /* public override float SpawnChance(NPCSpawnInfo spawnInfo)
         {

         }*/
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            if (Main.expertMode && !Main.masterMode)
            {
                NPC.lifeMax = (int)(NPC.lifeMax / 2);
                NPC.damage = (int)(NPC.damage / 2);
            }
            if (Main.masterMode)
            {
                NPC.lifeMax = (int)(NPC.lifeMax / 3);
                NPC.damage = (int)(NPC.damage / 3);
            }
        }        
        bool death; //Victory animation
        bool jump; //If it has jumped
        bool attackmode; //Wheter it is chasing a player
        bool teleporting; //is it in "teleporting" mode?
        bool onasphalt; //What do you think?
        bool lineofsight; //Ditto
        bool widelineofsight; //Line of sight but for full hitbox
        int passiveLimit = 300;

        Player player; //The player
        //Can store named varibles to the ai fields :)
        int PassiveTime //Time it it passive after spawning
        {
            get => (int)NPC.localAI[0];
            set => NPC.localAI[0] = value;
        }
        float CurrentDistance //Distance to player
        {
            get => NPC.localAI[1];
            set => NPC.localAI[1] = value;
        }
        int DetectionRange //Range to detect the player
        {
            get => (int)NPC.localAI[2];
            set => NPC.localAI[2] = value;
        }
        float MoveSpeed //Movement speed or smth
        {
            get => NPC.ai[0];
            set => NPC.ai[0] = value;
        }
        float JumpHeight //Take a guess
        {
            get => NPC.ai[1];
            set => NPC.ai[1] = value;
        }
        int TeleportTimer //Timer until it begins "teleporting"
        {
            get => (int)NPC.ai[2];
            set => NPC.ai[2] = value;
        }
        int ShootTimer //Shoot timer
        {
            get => (int)NPC.ai[3];
            set => NPC.ai[3] = value;
        }
        public override void OnSpawn(IEntitySource source)
        {
            DetectionRange = 500;
            NPC.damage = 0;
        }
        public override bool? CanFallThroughPlatforms()
        {
            if (player.position.Y > NPC.Bottom.Y && lineofsight && attackmode) // fall through platforms is player is below
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        public override void AI()
        {
            if (PassiveTime >= passiveLimit) //don't deal damage if in passive mode
                NPC.damage = 666;
            else
                NPC.damage = 0;

                player = Main.player[NPC.target];
            //distances
            float distanceX = player.Center.X - NPC.Center.X;
            float distanceY = player.Center.Y - NPC.Center.Y;
            CurrentDistance = Vector2.Distance(player.Center, NPC.Center); //distance between player and enemy
            lineofsight = Collision.CanHitLine(NPC.Center, 0, 0, player.Center, 0, 0);
            widelineofsight = Collision.CanHitLine(NPC.position, NPC.width, NPC.height, player.position, player.width, player.height);

            if (PassiveTime < passiveLimit)
            PassiveTime++;//3 seconds after spawned it does not attack unless attacked

            //graveward visuals
            if (!player.dead && CurrentDistance < 1750 && attackmode)
            {
                if (Main.GraveyardVisualIntensity < 1)
                {
                    Main.GraveyardVisualIntensity += 0.02f;
                }
            }
            else
            {
                if (Main.GraveyardVisualIntensity > 0)
                {
                    Main.GraveyardVisualIntensity -= 0.02f;
                }
            }
            if (!teleporting) //fail safe incase teleporting isn't ended correctly
            {
                NPC.alpha = 0;
                NPC.noTileCollide = false;
                NPC.rotation = 0;
                NPC.noGravity = false;
            }
            //NPC.spriteDirection = NPC.direction;

            int xtilepos = (int)(NPC.position.X + (float)(NPC.width / 2)) / 16;
            int ytilepos = (int)(NPC.Bottom.Y / 16) + 0;
            var tilePos = NPC.Bottom.ToTileCoordinates16();
            Tile tileStand = Main.tile[tilePos.X, tilePos.Y];

            //movement speed
            if (Framing.GetTileSafely(tilePos.X, tilePos.Y).TileType == TileID.Asphalt)//When on asphalt
            {
                onasphalt = true;
                if (lineofsight)
                    MoveSpeed = 15 + ((distanceX * distanceX) / 5000); //Effectivly only slows down when near player
                else
                    MoveSpeed = 15;

                if (MoveSpeed > 20) //movement speed cap
                    MoveSpeed = 20;

                if ((NPC.velocity.X > 5 || NPC.velocity.X < -5) && NPC.velocity.Y == 0) //particles
                {
                    if (Main.rand.Next(3) == 0)
                    {
                        var dust = Dust.NewDustDirect(new Vector2(NPC.position.X, NPC.Bottom.Y - 5), NPC.width, 5, 54, 0, -3);
                        dust.scale = 1f;
                    }
                }
            }
            else
            {
                if (NPC.velocity.Y == 0)
                {
                    onasphalt = false;
                }
                if (lineofsight)
                    MoveSpeed = 10 + ((distanceX * distanceX) / 5000); //Effectivly only slows down when near player
                else
                    MoveSpeed = 10;

                if (MoveSpeed > 15) //movement speed cap
                    MoveSpeed = 15;
            }
            //jump height

            JumpHeight = distanceY / 70;

            if (JumpHeight < -25)//cap jump height
            {
                JumpHeight = -25;
            }

            if (PassiveTime >= passiveLimit)
            {
                if (NPC.velocity.X > 0.1f)
                {
                    NPC.spriteDirection = 1;
                }
                if (NPC.velocity.X < -0.1f)
                {
                    NPC.spriteDirection = -1;
                }
                if (!player.dead)
                {
                    death = false; //players not dead so end death dance
                    if (CurrentDistance <= DetectionRange && widelineofsight)
                    {
                        if (!attackmode)
                        {
                            SoundEngine.PlaySound(SoundID.ScaryScream, NPC.Center);
                            //if (!GetInstance<ConfigurationsIndividual>().NoShake)
                            {
                                player.GetModPlayer<MiscFeatures>().screenshaker = true;
                            }
                        }
                        DetectionRange = 1000; //increase detection range once triggered
                        attackmode = true; //enter attack mode
                        TeleportTimer = 0; //Reset teleport timer
                    }
                    else //if cannot detect player or too far away begin teleport charge up
                    {
                        if (attackmode) //only when in attack mode
                            TeleportTimer++;
                        //Main.NewText("Teleporting in = " + NPC.ai[2]);
                    }
                    if (attackmode) //When targetting the player
                    {
                        //dust effect for debugging
                        /*var dust2 = Dust.NewDustDirect(new Vector2(player.Center.X + (player.velocity.X * 10), player.Center.Y + (player.velocity.Y * 10)), 0, 0, 294);
                        dust2.scale = 2;
                        dust2.noGravity = true;*/

                        if (Vector2.Distance(player.Center, NPC.Center) <= 1500f && !teleporting && TeleportTimer < (360 - 60))//stop shooting when about to teleport
                        {
                            if ((CurrentDistance >= 600f) || !widelineofsight)
                                ShootTimer++;
                            else
                                ShootTimer = 0;

                            if ((ShootTimer >= 120 && widelineofsight && CurrentDistance >= 600f) || (ShootTimer >= 90 && !widelineofsight))
                            {
                                /*if (Main.masterMode)
                                    projdamage = 50; //300
                                else if (Main.expertMode && !Main.masterMode)
                                    projdamage = 75; //300
                                else
                                    projdamage = 150; //300*/

                                float knockBack = 1;
                                int type = ModContent.ProjectileType<NPCs.NPCProjs.DerpMimicProj>();

                                Vector2 velocity = Vector2.Normalize(new Vector2(player.Center.X + (player.velocity.X * 10), player.Center.Y + (player.velocity.Y * 10)) - new Vector2(NPC.Center.X, NPC.Center.Y)) * 9;

                                SoundEngine.PlaySound(SoundID.Zombie87, NPC.Center);

                                if (Main.netMode != NetmodeID.MultiplayerClient)
                                {
                                    Vector2 perturbedSpeed = new Vector2(velocity.X, velocity.Y).RotatedByRandom(MathHelper.ToRadians(0));

                                    Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(NPC.Center.X + (5 * NPC.spriteDirection), NPC.Center.Y - 8), new Vector2(perturbedSpeed.X + player.velocity.X / 3, perturbedSpeed.Y + player.velocity.Y / 3), type, 333, knockBack);
                                }
                                for (int i = 0; i < 6; i++)
                                {
                                    ParticleOrchestrator.RequestParticleSpawn(clientOnly: true, ParticleOrchestraType.BlackLightningHit, new ParticleOrchestraSettings
                                    {
                                        PositionInWorld = new Vector2(NPC.Center.X, NPC.Center.Y),

                                    }, player.whoAmI);
                                }
                                for (int i = 0; i < 50; i++) //Black particles
                                {
                                    Vector2 perturbedSpeed = new Vector2(0, -8f).RotatedByRandom(MathHelper.ToRadians(360));

                                    var dust = Dust.NewDustDirect(NPC.Center, 0, 0, 109, perturbedSpeed.X, perturbedSpeed.Y);
                                    dust.noGravity = true;
                                    dust.scale = 2f;
                                }
                                ShootTimer = 0;
                            }
                        }
                        if (!teleporting) //movement when not teleporting
                        {
                            NPC.alpha = 0;
                            NPC.noTileCollide = false;
                            NPC.rotation = 0;
                            NPC.noGravity = false;

                            if (NPC.velocity.Y == 0 || onasphalt)//on ground or shortly after jumping have full movement control
                            {
                                if (distanceX <= -20)
                                {
                                    NPC.velocity.X = -MoveSpeed;
                                }
                                if (distanceX >= 20)
                                {
                                    NPC.velocity.X = +MoveSpeed;
                                }
                                if (distanceX < 25 && distanceX > -25)
                                {
                                    NPC.velocity.X *= 0.66f;
                                }
                            }
                            else //in air lower its speed control
                            {
                                if (distanceX <= -20)
                                {
                                    NPC.velocity.X = -MoveSpeed * 0.66f;
                                }
                                if (distanceX >= 20)
                                {
                                    NPC.velocity.X = +MoveSpeed * 0.66f;
                                }
                                if (distanceX < 30 && distanceX > -30)
                                {
                                    NPC.velocity.X *= 0.5f;
                                }
                            }
                            //jumping
                            if ((distanceX >= -75 && distanceX <= 75) && !jump && NPC.velocity.Y == 0 && player.position.Y + 40 < NPC.position.Y) //jump to attack player
                            {
                                NPC.velocity.Y = -12 + JumpHeight;

                                jump = true;
                            }

                            if (!jump && NPC.velocity.Y == 0 && !widelineofsight && player.position.Y - 10 < NPC.position.Y) //Jump if cannot detect player
                            {
                                NPC.velocity.Y = -15;
                                jump = true;
                            }

                            if (NPC.collideX && !jump && NPC.velocity.Y == 0 && (distanceX <= -50 || distanceX >= 50)) //Jump over obstacles in the way
                            {
                                NPC.velocity.Y = -12;
                                jump = true;
                            }
                            if (!jump && (!tileStand.HasTile || !Main.tileSolid[tileStand.TileType]) && NPC.velocity.Y == 0 && JumpHeight < 0) //Try to jump over gaps
                            {
                                NPC.velocity.Y = -12 + JumpHeight;
                                jump = true;
                            }
                        }
                    }
                }
                //"Teleporting" code
                if (TeleportTimer > (360 - 120)) //Teleport warning
                {
                    for (int i = 0; i < 1; i++)
                    {
                        ParticleOrchestrator.RequestParticleSpawn(clientOnly: true, ParticleOrchestraType.BlackLightningSmall, new ParticleOrchestraSettings
                        {
                            PositionInWorld = new Vector2(NPC.position.X + Main.rand.Next(0, NPC.width), NPC.position.Y + Main.rand.Next(0, NPC.height)),

                        }, player.whoAmI);
                    }
                }
                if ((TeleportTimer >= 360 || CurrentDistance > 2000 && attackmode) && !teleporting) //Start teleport if behind tiles for too long or player gets too far away (+1250) (instanly teleport if very far away)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        ParticleOrchestrator.RequestParticleSpawn(clientOnly: true, ParticleOrchestraType.BlackLightningHit, new ParticleOrchestraSettings
                        {
                            PositionInWorld = new Vector2(NPC.Center.X, NPC.Center.Y),

                        }, player.whoAmI);
                    }
                    for (int i = 0; i < 50; i++) //Black particles
                    {
                        Vector2 perturbedSpeed = new Vector2(0, -8f).RotatedByRandom(MathHelper.ToRadians(360));

                        var dust = Dust.NewDustDirect(NPC.Center, 0, 0, 109, perturbedSpeed.X, perturbedSpeed.Y);
                        dust.noGravity = true;
                        dust.scale = 2f;
                    }
                    //SoundEngine.PlaySound(SoundID.Item104 with { Volume = 2, Pitch = -0f}, player.Center);
                    SoundEngine.PlaySound(new SoundStyle("StormDiversMod/Assets/Sounds/Statuemimic_scare") with { Volume = 1.5f, MaxInstances = 1 }, NPC.Center);

                    NPC.velocity *= 0;
                    teleporting = true;
                }
                if (teleporting) //teleporting
                {
                    //even when not attacking it may still need to be in this mode to escape tiles
                    ShootTimer = 0;
                    NPC.alpha = 150;
                    NPC.noTileCollide = true;
                    NPC.noGravity = true;
                    if (!player.dead) //only follow player if alive
                    {
                        Vector2 teleportPos = player.Center + new Vector2(0, -20);
                        Vector2 vectorToIdlePosition = teleportPos - NPC.Center;
                        float distanceToIdlePosition = vectorToIdlePosition.Length();
                        float speed = 30;
                        Dust dust;
                        Vector2 position = NPC.position;
                        dust = Main.dust[Terraria.Dust.NewDust(position, NPC.width, NPC.height, 109, NPC.velocity.X * -0.5f, NPC.velocity.Y * -0.5f, 0, new Color(255, 255, 255), 1f)];
                        dust.noGravity = true;
                        dust.scale = 1.5f;

                        if (distanceToIdlePosition > 10f)
                        {
                            vectorToIdlePosition.Normalize();
                            vectorToIdlePosition *= speed;
                        }
                        NPC.velocity = (NPC.velocity * (10 - 1) + vectorToIdlePosition) / 10;
                    }
                    NPC.rotation = (float)Math.Atan2((double)NPC.velocity.Y, (double)NPC.velocity.X) + 1.57f;
                }
                if (((player.velocity.Y == 0 && CurrentDistance < 250) || (player.velocity.Y != 0 && CurrentDistance < 150)) && lineofsight && teleporting) //Stop teleporting when near player and line of sight, greater distance if player is on ground
                {
                    SoundEngine.PlaySound(SoundID.Item104 with { Volume = 2, Pitch = -0f }, player.Center);

                    for (int i = 0; i < 6; i++)
                    {
                        ParticleOrchestrator.RequestParticleSpawn(clientOnly: true, ParticleOrchestraType.BlackLightningHit, new ParticleOrchestraSettings
                        {
                            PositionInWorld = new Vector2(NPC.Center.X, NPC.Center.Y),

                        }, player.whoAmI);
                    }
                    for (int i = 0; i < 50; i++) //Black particles
                    {
                        Vector2 perturbedSpeed = new Vector2(0, -8f).RotatedByRandom(MathHelper.ToRadians(360));

                        var dust = Dust.NewDustDirect(NPC.Center, 0, 0, 109, perturbedSpeed.X, perturbedSpeed.Y);
                        dust.noGravity = true;
                        dust.scale = 2f;
                    }
                    NPC.velocity.Y *= 0.5f; //likes to do a super jump
                    teleporting = false;
                }
                /*if (dociletime <= 0 && NPC.velocity.Y == 0 && !teleporting) //After 10 seconds of not being in player range return to docile 
                {
                    attackmode = false;
                    distancefear = 500; //reset orignal trigger range
                    npcframe = 0; //Stays on frame 0 if no fear
                    TeleportTimer = 0;
                    ShootTimer = 0;
                    //teleporting = false;
                }*/
                if (NPC.velocity.Y == 0)
                {
                    jump = false;
                }
                if (player.dead) //victory animation
                {
                    //dociletime--;
                    if (teleporting) //if it's teleporting while player dies finish it in one of 2 ways
                    {
                        var tileCenter = NPC.Center.ToTileCoordinates16();

                        /*Vector2 npclocation; //get npc tile postion
                        npclocation.X = NPC.Center.X;
                        npclocation.Y = NPC.Center.Y;

                        int xcursor = (int)(npclocation.X / 16);
                        int ycursor = (int)(npclocation.Y / 16);*/
                        Tile tile = Main.tile[tileCenter.X, tileCenter.Y];

                        if (!tile.HasTile || !Main.tileSolid[tile.TileType])//end teleporting if not in tiles
                            teleporting = false;
                        else //fail safe if player dies while it is in tiles
                            NPC.velocity.Y = -5; //moves up until it's no longer in tiles
                    }
                    if (NPC.velocity.Y == 0)
                    {
                        attackmode = false;
                        death = true; //start dancing when standing on ground
                    }
                    if (!teleporting)//reset teleporting timer
                        TeleportTimer = 0;

                    NPC.velocity.X *= 0.98f;
                    ShootTimer = 0;
                    DetectionRange = 500;
                }
            }
            else
            {
                if (NPC.velocity.Y < 5)
                {
                    NPC.velocity.Y += 0.5f;
                }
            }

            foreach (var p in Main.ActiveProjectiles) //Calm it with purifcation powder
            {
                if (p.type == ProjectileID.PurificationPowder && Vector2.Distance(p.Center, NPC.Center) < 30 && !teleporting)
                {
                    if (PassiveTime >= passiveLimit)
                    SoundEngine.PlaySound(SoundID.Item104 with { Volume = 2, Pitch = -0f }, NPC.Center);

                    PassiveTime = 0;
                    DetectionRange = 500;
                    NPC.velocity.X *= 0.5f;
                    attackmode = false;
                    if (NPC.velocity.Y == 0)
                        jump = false;
                    ShootTimer = 0;
                    NPC.AddBuff(BuffID.Lovestruck, 300);
                }
            }
        }
        int npcframe = 0;

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            if (target.dead)
            {
                SoundEngine.PlaySound(SoundID.ScaryScream with{Volume = 1, Pitch = -1f, MaxInstances = -1}, NPC.Center);
            }
        }
        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;
            if (attackmode)
            {
                NPC.frame.Y = npcframe * frameHeight;
                if (NPC.velocity.Y == 0)
                {
                    if (NPC.frameCounter > 3)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe <= 0 || npcframe >= 5) //Cycles through frames 1-4 when running on ground
                    {
                        npcframe = 1;
                    }
                }
                else if (NPC.velocity.Y != 0)
                {
                    if (NPC.frameCounter > 4)
                    {
                        npcframe++;
                        NPC.frameCounter = 0;
                    }
                    if (npcframe <= 4 || npcframe >= 9) //Cycles through frames 5-8 when in the air
                    {
                        npcframe = 5;
                    }
                }
            }
            if (death)
            {
                NPC.frame.Y = npcframe * frameHeight;
                if (NPC.frameCounter > 5)
                {
                    npcframe++;
                    NPC.frameCounter = 0;
                }
                if (npcframe <= 8 || npcframe >= 12) //Cycles through frames 9-11 when player is dead (dance victory)
                {
                    npcframe = 9;
                }
            }
            if (!attackmode && !death)
            {
                NPC.frame.Y = npcframe * frameHeight;
                npcframe = 0; //Stays on frame 0 if no fear
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            /*if (Main.netMode == NetmodeID.Server)
            {
                // We don't want Mod.Find<ModGore> to run on servers as it will crash because gores are not loaded on servers
                return;
            }*/
            //attacking make it hostile
            if (!attackmode)
            {
                SoundEngine.PlaySound(SoundID.ScaryScream, NPC.Center);
                player.GetModPlayer<MiscFeatures>().screenshaker = true;
            }
            PassiveTime = passiveLimit; //ignore startup cooldown
            DetectionRange = 1000; //Grealty increase aggro range
            attackmode = true; //Enable attack mode

            //shoottime = 100;
            for (int i = 0; i < 10; i++)
            {
                var dust = Dust.NewDustDirect(new Vector2(NPC.Center.X - 10, NPC.Center.Y - 20), 20, 20, 5);
            }
            if (NPC.life <= 0)          //this make so when the npc has 0 life(dead) he will spawn this
            {
                SoundEngine.PlaySound(SoundID.ScaryScream with { Volume = 2, Pitch = -1f, MaxInstances = -1 }, NPC.Center);
                /* Gore.NewGore(NPC.position, NPC.velocity, mod.GetGoreSlot("VortCannonGore1"), 1f);   //make sure you put the right folder name where your gores is located and the right name of gores
                 Gore.NewGore(NPC.position, NPC.velocity, mod.GetGoreSlot("VortCannonGore2"), 1f);     
                 Gore.NewGore(NPC.position, NPC.velocity, mod.GetGoreSlot("VortCannonGore3"), 1f);
                 Gore.NewGore(NPC.position, NPC.velocity, mod.GetGoreSlot("VortCannonGore4"), 1f);
                 Gore.NewGore(NPC.position, NPC.velocity, mod.GetGoreSlot("VortCannonGore5"), 1f);
                */
                for (int i = 0; i < 2; i++)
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

                /*int type = ModContent.NPCType<DerpMimic>();
                NPC.NewNPC(NPC.GetSource_FromAI(), (int)Math.Round(NPC.Center.X), (int)Math.Round(NPC.Center.Y), type);*/

                for (int i = 0; i < 100; i++)
                {
                    var dust = Dust.NewDustDirect(new Vector2(NPC.position.X, NPC.position.Y), NPC.width, NPC.height, 5);
                    dust.scale = 1.5f;
                    dust.velocity *= 2;
                }
            }
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Items.Furniture.DerplingTrophyItem>(), 1));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Items.Vanitysets.UltimateFearMask>(), 1));

        }
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D texture = (Texture2D)Mod.Assets.Request<Texture2D>("NPCs/DerpMimic");

            //Vector2 drawOrigin = new Vector2(texture.Width * 0.5f, NPC.height * 0.5f);
            if (jump ||teleporting)
            {
                for (int k = 0; k < NPC.oldPos.Length; k++)
                {
                    Vector2 drawPos = (NPC.oldPos[k] - Main.screenPosition) + NPC.frame.Size() / 2f + new Vector2(-23, -22);
                    Color color = NPC.GetAlpha(drawColor) * ((NPC.oldPos.Length - k) / (float)NPC.oldPos.Length);
                    Main.EntitySpriteDraw(texture, drawPos, NPC.frame, color, NPC.rotation, NPC.frame.Size() / 2f, NPC.scale, NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
            }

            Texture2D texture2 = (Texture2D)Mod.Assets.Request<Texture2D>("NPCs/DerpMimic");
            if (attackmode)
            {
                float speen1 = 9f + 3f * (float)Math.Cos((float)Math.PI * 2f * Main.GlobalTimeWrappedHourly);
                Vector2 spinningpoint = Vector2.UnitX * speen1;
                Color color2 = Color.Black * (speen1 / 12f) * 0.8f;
                color2.A /= 2;
                for (float speen2 = 0f; speen2 < (float)Math.PI * 2f; speen2 += (float)Math.PI / 2f)
                {
                    Vector2 finalpos = NPC.position + new Vector2(0, 20) + spinningpoint.RotatedBy(speen2);
                    spriteBatch.Draw(texture2, new Vector2(finalpos.X - screenPos.X + (float)(NPC.width / 2) * NPC.scale, finalpos.Y - screenPos.Y + (float)NPC.height * NPC.scale / Main.npcFrameCount[NPC.type] + 4f * NPC.scale), NPC.frame, color2, NPC.rotation, NPC.frame.Size() / 2f, NPC.scale, NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
            }
            return true;
        }
    }
}