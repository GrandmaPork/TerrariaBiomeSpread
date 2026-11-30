using TerrariaCorruption.Utility;
using System;
using System.Threading.Tasks;
using Vintagestory.API;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TerrariaCorruption.Entities.Behaviors
{
    /// <summary>
    /// Handles the motion behavior of falling meteors.
    /// </summary>
    class EntityBehaviorFallingMeteorMotion : EntityBehaviorMeteorMotionBase
    {
        private ICoreServerAPI sapi;
        private ICoreAPI api;
        private float distance;
        private AssetLocation[] MeteorSounds { get; } = {
            new AssetLocation("terrariacorruption", "sounds/effect/meteor_rumble_fade1_double"),
            new AssetLocation("terrariacorruption", "sounds/effect/meteor_rumble_fade2_double"),
            new AssetLocation("terrariacorruption", "sounds/effect/meteor_rumble_fade3_double")
        };

        private int IdleSoundLengthInMilliseconds { get; } = 2000;
        private long IdleSoundStartTime { get; set; } = 0;
        private int RotationAxisToIgnore { get; set; }

        /// <summary>
        /// Returns the registered behavior name.
        /// </summary>
        public override string PropertyName()
        {
            return "fallingmeteormotion";
        }

        /// <summary>
        /// Creates the falling meteor motion behavior (empty).
        /// </summary>
        public EntityBehaviorFallingMeteorMotion(Entity entity) : base(entity) { }

        /// <summary>
        /// Initializes translation, rotation, particles, and direction metadata.
        /// </summary>
        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            base.Initialize(properties, attributes);

            api = this.entity.Api;

            RotationAxisToIgnore = Rand.Next(0, 3);

            DetermineMeteorRotation(200, 1600);

            InitializeMeteorParticles();

            //-- The meteor direction is stored as an attribute and used to calculate meteorite placement and shrapnel, since entity.PreviousServerPos is never assigned --//

            if (api.Side == EnumAppSide.Server)
            {
                sapi = (ICoreServerAPI)api;
                //if (MeteorsModSystem.regionalDestination == null) return;
                if (sapi.World.AllOnlinePlayers.Length > 0 && MeteorsModSystem.regionalDestination != null)
                {
                    Vec3d direction = PointToDestination();
                    entity.Attributes.SetVec3i("direction", direction.AsVec3i);

                    sapi.Logger.Notification("destinationVector: " + direction);
                    DetermineMeteorTranslation(direction);
                }
            }
        }
        /// <summary>
        /// Updates motion, particles, and periodic rumble sounds.
        /// </summary>
        public override void OnGameTick(float deltaTime)
        {
            CalculateEntityTransforms(deltaTime);

            base.OnGameTick(deltaTime);

            UpdateMeteorParticles();
            SpawnMeteorParticles();

            if (entity.Api.Side == EnumAppSide.Server)
            {
                if ((IdleSoundStartTime + IdleSoundLengthInMilliseconds) / 2 < entity.World.ElapsedMilliseconds)
                {
                    entity.World.PlaySoundAt(MeteorSounds[Rand.Next(0, MeteorSounds.Length)], entity, null, true, 512, 0.62f);

                    IdleSoundStartTime = entity.World.ElapsedMilliseconds;
                }
            }
        }
        /// <summary>
        /// Calculates the falling direction with the given speed
        /// </summary>
        public void DetermineMeteorTranslation(Vec3d direction)
        {
            //float newHorizontalSpeed = (sapi.WorldManager.MapSizeY - 120) / 10; // v = d/t 
            //int randomHorizontalSpeed = Rand.Next((int)newHorizontalSpeed - 1, (int)newHorizontalSpeed + 1);
            ////int randomVerticalSpeed = Rand.Next(verticalSpeed.Min, verticalSpeed.Max);
            //int newVerticalSpeed = 10;

            float meteorSpeed = 50; // vector is already normalized so it only needs one value for both speeds

            RandomTranslation.X = (float)direction.X * meteorSpeed;
            //sapi.Logger.Notification("RandomTranslation.X: " + RandomTranslation.X);
            RandomTranslation.Y = (float)direction.Y * meteorSpeed; // randomVerticalSpeed is left positive since the direction vector is already normalized and points downward
            //sapi.Logger.Notification("RandomTranslation.Y: " + RandomTranslation.Y);
            RandomTranslation.Z = (float)direction.Z * meteorSpeed;
            //sapi.Logger.Notification("RandomTranslation.Z: " + RandomTranslation.Z);

            //RandomTranslation.X = (float)direction.X * randomHorizontalSpeed;
            //RandomTranslation.Y = (float)direction.Y * newVerticalSpeed; // randomVerticalSpeed is left positive since the direction vector is already normalized and points downward
            //RandomTranslation.Z = (float)direction.Z * (randomHorizontalSpeed - RandomTranslation.X);
        }
        /// <summary>
        /// Calculates randomized rotation periods for the meteor.
        /// </summary>
        protected void DetermineMeteorRotation(int minRotation, int maxRotation)
        {
            switch (RotationAxisToIgnore)
            {
                case 0:
                    RandomRotation.X = 0;
                    RandomRotation.Y = Rand.Next(minRotation, maxRotation);
                    RandomRotation.Z = Rand.Next(minRotation, maxRotation);
                    break;
                case 1:
                    RandomRotation.X = Rand.Next(minRotation, maxRotation);
                    RandomRotation.Y = 0;
                    RandomRotation.Z = Rand.Next(minRotation, maxRotation);
                    break;
                case 2:
                    RandomRotation.X = Rand.Next(minRotation, maxRotation);
                    RandomRotation.Y = Rand.Next(minRotation, maxRotation);
                    RandomRotation.Z = 0;
                    break;
                default:
                    break;
            }
        }
        protected override void CalculateEntityTransforms(float deltaTime)
        {
            EntityTransforms.Pitch = CalculateMeteorPitch();
            EntityTransforms.Roll = CalculateMeteorRoll();
            EntityTransforms.Yaw = CalculateMeteorYaw();

            EntityTransforms.X += RandomTranslation.X * deltaTime;
            EntityTransforms.Y += RandomTranslation.Y * deltaTime;
            EntityTransforms.Z += RandomTranslation.Z * deltaTime;
        }
        private float CalculateMeteorPitch()
        {
            if (RandomRotation.X > 0)
                return (entity.World.ElapsedMilliseconds / RandomRotation.X) % GameMath.TWOPI;
            else
                return 0;
        }
        private float CalculateMeteorRoll()
        {
            if (RandomRotation.Y > 0)
                return (entity.World.ElapsedMilliseconds / RandomRotation.Y) % GameMath.TWOPI;
            else
                return 0;
        }
        private float CalculateMeteorYaw()
        {
            if (RandomRotation.Z > 0)
                return (entity.World.ElapsedMilliseconds / RandomRotation.Z) % GameMath.TWOPI;
            else
                return 0;
        }

        protected override void InitializeMeteorParticles()
        {
            #region Meteor Particles Options
            MeteorParticles.GravityEffect = -0.01f;
            MeteorParticles.WindAffected = true;

            MeteorParticles.MinSize = 1.0f;
            MeteorParticles.MaxSize = 5.0f;
            MeteorParticles.SizeEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, -2);

            MeteorParticles.MinQuantity = 4;
            MeteorParticles.AddQuantity = 25;

            MeteorParticles.LifeLength = 1.5f;
            MeteorParticles.addLifeLength = 0.5f;

            MeteorParticles.ShouldDieInLiquid = true;

            MeteorParticles.Color = ColorUtil.ColorFromRgba(255, 255, 255, Rand.Next(100, 255));
            MeteorParticles.OpacityEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEARREDUCE, 255);
            MeteorParticles.BlueEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEARREDUCE, Rand.Next(0, 150));
            MeteorParticles.GreenEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEARREDUCE, Rand.Next(150, 255));
            MeteorParticles.RedEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEARREDUCE, 255);

            MeteorParticles.VertexFlags = Rand.Next(150, 255);

            MeteorParticles.ParticleModel = EnumParticleModel.Quad;

            #endregion
            UpdateMeteorParticles();
        }
        protected override void UpdateMeteorParticles()
        {
            MeteorParticles.MinPos = entity.Pos.XYZ + new Vec3d(-entity.Properties.Client.Size / 2, -entity.Properties.Client.Size / 2, -entity.Properties.Client.Size / 2);
            MeteorParticles.AddPos = new Vec3d(entity.Properties.Client.Size, entity.Properties.Client.Size, entity.Properties.Client.Size);

            MeteorParticles.MinVelocity = new Vec3f(RandomTranslation.X * 0.1f, 0, RandomTranslation.Z * 0.1f);
        }
        /// <summary>
        /// Picks a player to spawn a meteor near, the points the meteor towards the chosen victim zone
        /// </summary>
        /// <returns></returns>
        private Vec3d PointToDestination()
        {
            BlockPos destination = MeteorsModSystem.regionalDestination;
            sapi.Logger.Notification("destination: " + destination);
            BlockPos spawn = sapi.World.DefaultSpawnPosition.AsBlockPos;
            //sapi.Logger.Notification("spawn: " + spawn);

            BlockPos playerPos = sapi.World.NearestPlayer(spawn.X, spawn.Y, spawn.Z).Entity.Pos.AsBlockPos; // will be changed to pick a random player unrelated to spawn
            playerPos = playerPos.Sub(spawn);
            sapi.Logger.Notification("playerPos: " + playerPos);

            //if (playerPos == null || destination == null) return null;
            BlockPos destinationVector = new BlockPos(
                destination.X - playerPos.X,
                destination.Y - (sapi.WorldManager.MapSizeY - 10),
                destination.Z - playerPos.Z);

            //sapi.Logger.Notification("destinationVector: " + destinationVector);

            return new Vec3d(destinationVector.AsVec3i.X, destinationVector.AsVec3i.Y, destinationVector.AsVec3i.Z).Normalize();
        }
        //
    }
}
