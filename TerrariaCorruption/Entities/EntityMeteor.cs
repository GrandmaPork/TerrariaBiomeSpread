using Newtonsoft.Json.Linq;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

#nullable disable

namespace TerrariaCorruption.Entities
{
    public class EntityMeteor : Entity
    {
        private ICoreServerAPI sapi;
        private IServerChunk testChunk = null;
        private IServerChunk chunksLoaded = null;
        private BlockPos[] test;
        private List<BlockPos> test2 = new List<BlockPos>();
        private List<BlockPos> chunkIndex = new List<BlockPos>();
        private int i = 0;
        private int j = 0;
        //public override void PreInitialize()
        //{

        //}
        private Block shadowOrb;
        public override void Initialize(EntityProperties properties, ICoreAPI api, long InChunkIndex3d)
        {
            base.Initialize(properties, api, InChunkIndex3d);
            sapi = api as ICoreServerAPI;
            shadowOrb = World.GetBlock(new AssetLocation("terrariacorruption", "shadoworb"));
            PlayEntitySound("death");
        }
        /// <summary>
        /// do NOT run this every tick. change soon
        /// </summary>
        /// <param name="dt"></param>
        public override void OnGameTick(float dt)
        {
            if (Api.Side == EnumAppSide.Server)
            {
            }
        }
        // <summary>
        // replace entity with shadow orb (works in current commit)
        // </summary>
        public override void OnCollided()
        {
            if (Api.Side == EnumAppSide.Server)
            {
                //(Api as ICoreServerAPI).ModLoader.GetModSystem<MeteorsModSystem>().NotifyCrash(Pos.AsBlockPos);
                sapi.Logger.Notification("meteor collided with block at " + Pos.AsBlockPos);
            }
            PlayEntitySound("death");
            this.Die(EnumDespawnReason.Death, new DamageSource() { Type = EnumDamageType.Fire });
            World.BlockAccessor.SetBlock(shadowOrb.BlockId, Pos.AsBlockPos.AddCopy(0, 0, 0));
        }
        // <summary>
        // seperated from OnCollided in case entity never collides with block
        // </summary>
        // <param name="despawn"></param>
        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            //base.OnEntityDespawn(despawn);
            for (i = 0; i < chunkIndex.Count; i++)
            {
                sapi.WorldManager.UnloadChunkColumn(chunkIndex[i].X, chunkIndex[i].Z); // unload previously force loaded chunks
            }
        }
        //
    }
}