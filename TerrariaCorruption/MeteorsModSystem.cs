using System;
using System.Threading;



// Lets us use collections like List and HashSet.
// These are similar to arrays, but more flexible.
using TerrariaCorruption.Utility;
using TerrariaCorruption.EntityRenderers;
using TerrariaCorruption.Entities;
using Vintagestory.API.Client;



// Vintage Story API imports
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TerrariaCorruption
{
    public class MeteorsModSystem : ModSystem
    {
        //public static BlockPos shadowOrb1; // make array at some point
        //public static BlockPos shadowOrb2;
        //public static BlockPos shadowOrb3;
        static BlockPos[] shadowOrb = new BlockPos[3]; // double check before using
        private ICoreServerAPI sapi;
        public static Vec3i spawn;
        private static readonly Random rnd = new Random(); // "static" means all instances share one generator.
        public float timer = 0;
        public int speed = 10; // blocks per second, should take roughly 9 seconds to reach the ground. Since v = d/t, we will need to divide the distance by 9 to get the horizontal velocity
        public static BlockPos regionalDestination;
        // meteoric expansion
        //--------------------------------------------------------------
        //protected override Type EntityTypeToSpawn { get; set; }
        //protected override int MinSpawnTime { get; set; }a
        //protected override int MaxSpawnTime { get; set; }
        //protected override int MinSpawnDistance { get; set; }
        //protected override int MaxSpawnDistance { get; set; }
        //protected override double NextSpawn { get; set; }
        //--------------------------------------------------------------
        //public override void Start(ICoreAPI api)
        //{
        //    //Mod.Logger.Notification("Hello from terrariacorruption mod: " + api.Side);
        //}
        //public override void StartClientSide(ICoreClientAPI api)
        //{
        //    //Mod.Logger.Notification("Hello from terrariacorruption mod: " + api.Side);
        //}
        public override void StartServerSide(ICoreServerAPI api)
        {
            Mod.Logger.Notification("Hello from terrariacorruption mod server side: " + Lang.Get("terrariacorruption:hello"));
            // Save the server API into our variable
            sapi = api;

            MeteoricExpansionHelpers.InitializeHelpers(sapi.World.Seed);
            LoadFavoredShadowOrbs(); // Begin loading chunks with shadow orbs (they will register themselves when they are loaded with a limit of 3)

            //api.Event.RegisterGameTickListener(SpawnMeteors, 10000, 200000); // ms
        }
        /// <summary>
        /// spawns a meteor above the player at y240 and calls <see cref="PointToDestination(Entity meteor, BlockPos pos)"/> to set the destination of the meteor
        /// </summary>
        /// <param name="api"></param>
        public void SpawnMeteors(float dt) // idk why float dt is needed but it wont work without it
        {
            //timer += dt;

            //if (timer <= 2) return; // 200 seconds x4
            //timer = 0;
            if (sapi.Side != EnumAppSide.Server) return; // only run on server side
            Mod.Logger.Notification("Spawn meteors is run");
            spawn = sapi.World.DefaultSpawnPosition.AsBlockPos.AsVec3i;

            string entityCode = typeof(EntityMeteor).ToString();
            if (entityCode == null) return;

            EntityProperties type = sapi.World.GetEntityType(new AssetLocation("terrariacorruption", "shadowmeteor"));
            if (type == null)
            {
                sapi.Logger.Warning("Meteor doesn't exist: " + entityCode);
                return;
            }

            EntityPos playerPos = sapi.World.NearestPlayer(spawn.X, spawn.Y, spawn.Z).Entity.Pos;
            if (playerPos == null) return;
            BlockPos playerBlock = playerPos.AsBlockPos;
            Entity meteor = sapi.World.ClassRegistry.CreateEntity(type);
            meteor.Pos.SetFrom(new EntityPos(playerPos.X, sapi.WorldManager.MapSizeY, playerPos.Z));
            meteor.World = sapi.World;


            // Spawn a meteor at the generated position
            FindRegionalDestination(playerBlock);
            sapi.World.SpawnEntity(meteor);
        }
        /// <summary>
        /// Takes the player position then draws a vector towards spawn plus an additional 50 blocks, then loads a few chunks around that position.
        /// </summary>
        /// <param name="playerPos"></param>
        private void FindRegionalDestination(BlockPos playerPos)
        {
            Vec3i differenceVector = spawn - playerPos.AsVec3i; // points from player to spawn
            Vec2d newDifference = FinalDestination(differenceVector);

            //Vec3d directionVector = new Vec3d(differenceVector.X, differenceVector.Y, differenceVector.Z).Normalize();

            regionalDestination = new BlockPos((int)newDifference.X, 110, (int)newDifference.Y);
            Mod.Logger.Notification("Meteor destination set to: " + regionalDestination); // confirmed to be correct

            sapi.WorldManager.LoadChunkColumn(regionalDestination.X, regionalDestination.Z); // Load the chunk where the meteor will land. Unloading the function needs to be handled when the shadow orb is destroyed, or if the maximum chunks allowed by this mod are exceeded! This is so the corruption spreads while you aren't near it
        }
        /// <summary>
        /// Points the spawn vector an additional 50 blocks away from the player
        /// </summary>
        /// <param name="spawnVector"></param>
        /// <returns></returns>
        private Vec2d FinalDestination(Vec3i differenceVector)
        {
            Vec2d difference2d = new Vec2d(differenceVector.X, differenceVector.Z);

            double distance = difference2d.Length() + 50;
            Vec2d newDifference = difference2d.Normalize();

            return new Vec2d(newDifference.X * distance, newDifference.Y * distance);
        }
        public void LoadFavoredShadowOrbs()
        {
            for (int i = 0; i < shadowOrb.Length; i++)
            {
                if (shadowOrb[i] != null)
                {
                    sapi.WorldManager.LoadChunkColumn(shadowOrb[i].X, shadowOrb[i].Z, true);
                    Mod.Logger.Notification("Loading chunk column for favored shadow orb at " + shadowOrb[i]);
                }
            }
            //sapi.WorldManager.LoadChunkColumn(shadowOrb2.X / 16, shadowOrb2.Z / 16);
            //sapi.WorldManager.LoadChunkColumn(shadowOrb3.X / 16, shadowOrb3.Z / 16);
        }
        /// <summary>
        /// Check for null before calling function
        /// </summary>
        /// <param name="orb"></param>
        public static void AskToBeFavored(BlockPos orb)
        {
            if (orb == null) return;

            int limit = 3; // Limit of 3 favored shadow orbs. if denied, force unload self chunk
            int ongoing = 0;
            if (ongoing < limit)
            {
                ongoing++;
                //shadowOrb1 = orb;
                shadowOrb[ongoing] = orb;
                //sapi.Logger.Notification("Favored shadow orb at: " + orb);
            }
            else
            {
                //if (Mod == null) return;
                //Mod.Logger.Notification("Favored shadow orb limit reached. Ignoring request for orb at " + orb); // ignore the request
            }

        }
        /// <summary>
        /// some chunks will not be unloaded properly and that's fine since it will allow further spread and the chunks will be loaded properly after a rejoin
        /// </summary>
        /// <param name="pos"></param>
        public void LoadCrashSite(BlockPos pos)
        {
            //BlockPos start = null; // not sure how to solve this yet. i think horizontal speed is going to have a small, random offset but should be based on the distance and the vertical speed should always be made constant. right now the meteors go in the right direction but where they land is too unpredictable and at least 3 need to actually strike a loaded chunk.
            //start.X = pos.X - 4*16;
            //start.Z = pos.Z - 4 * 16;

            //sapi.WorldManager.LoadChunkColumn(pos.X, pos.Z);

        }
        public void NotifyCrash(BlockPos pos)
        {
            Mod.Logger.Notification("A meteor has landed at: " + pos.AsVec3i.AsBlockPos);
        }
        //
    }
}