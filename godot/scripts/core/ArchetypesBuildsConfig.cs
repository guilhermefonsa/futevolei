using System;
using System.Collections.Generic;

namespace Ginga.Core
{
    public sealed class ConfigLoadResult<T>
    {
        public T Config { get; }
        public bool IsFallback { get; }
        public IReadOnlyList<string> Errors { get; }
        public IReadOnlyList<string> Warnings { get; }

        public ConfigLoadResult(T config, bool isFallback, IReadOnlyList<string> errors, IReadOnlyList<string> warnings)
        {
            Config = config;
            IsFallback = isFallback;
            Errors = errors ?? Array.Empty<string>();
            Warnings = warnings ?? Array.Empty<string>();
        }
    }

    public sealed class ArchetypeModifiers
    {
        public float MoveSpeedMult { get; set; } = 1.0f;
        public float MagnusMult { get; set; } = 1.0f;
        public float PerfectWindowMult { get; set; } = 1.0f;
        public float PeixinhoCooldownMult { get; set; } = 1.0f;
        public float PeixinhoReachMult { get; set; } = 1.0f;
    }

    public sealed class SpecialDefinition
    {
        public string Id { get; set; } = "";
        public float CooldownS { get; set; } = 10.0f;
        public int PostNetDelayMs { get; set; } = 0;
        public float LateralShiftM { get; set; } = 0f;
        public float MaxInterceptZM { get; set; } = 2.6f;
        public float SpikeSpeedMult { get; set; } = 1.0f;
    }

    public sealed class ArchetypeDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int UnlockCostStars { get; set; }
        public ArchetypeModifiers Modifiers { get; set; } = new ArchetypeModifiers();
        public SpecialDefinition Special { get; set; } = new SpecialDefinition();
    }

    public sealed class SuperMoveDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int GingaCost { get; set; } = 100;
        public float SpeedMult { get; set; } = 1.45f;
        public int HitstopMs { get; set; } = 180;
        public float CraterRadiusM { get; set; } = 1.6f;
        public float CraterDurationS { get; set; } = 6.0f;
        public float CraterSlowMult { get; set; } = 0.60f;
        public int HeroicDefenseGingaBonus { get; set; } = 25;

        public float HitstopS => HitstopMs / 1000.0f;
    }

    public sealed class BlessingDefinition
    {
        public string Id { get; set; } = "";
        public string Slot { get; set; } = "";
        public string Name { get; set; } = "";
        public float[] ExtraGingaOnPerfectReception { get; set; }
        public float[] ThirdTouchSpeedMult { get; set; }
        public float[] KnockbackM { get; set; }
        public float[] ReachMult { get; set; }
        public float[] RecoveryReductionMult { get; set; }

        public static float GetLevelValue(float[] values, int level, float fallback)
        {
            if (values == null || values.Length != 3)
                return fallback;
            int idx = level <= 1 ? 0 : (level >= 3 ? 2 : level - 1);
            return values[idx];
        }

        public float GetExtraGinga(int level = 1, float fallback = 0f) =>
            GetLevelValue(ExtraGingaOnPerfectReception, level, fallback);

        public float GetThirdTouchSpeedMult(int level = 1, float fallback = 1.0f) =>
            GetLevelValue(ThirdTouchSpeedMult, level, fallback);

        public float GetKnockbackM(int level = 1, float fallback = 0f) =>
            GetLevelValue(KnockbackM, level, fallback);

        public float GetReachMult(int level = 1, float fallback = 1.0f) =>
            GetLevelValue(ReachMult, level, fallback);

        public float GetRecoveryReductionMult(int level = 1, float fallback = 1.0f) =>
            GetLevelValue(RecoveryReductionMult, level, fallback);
    }

    public sealed class ArchetypesBuildsConfig
    {
        private readonly Dictionary<string, ArchetypeDefinition> _archetypesById =
            new Dictionary<string, ArchetypeDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, SuperMoveDefinition> _superMovesById =
            new Dictionary<string, SuperMoveDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, BlessingDefinition> _blessingsById =
            new Dictionary<string, BlessingDefinition>(StringComparer.Ordinal);

        public IReadOnlyList<ArchetypeDefinition> Archetypes { get; }
        public IReadOnlyList<SuperMoveDefinition> SuperMoves { get; }
        public IReadOnlyList<BlessingDefinition> Blessings { get; }

        public ArchetypesBuildsConfig(
            IReadOnlyList<ArchetypeDefinition> archetypes,
            IReadOnlyList<SuperMoveDefinition> superMoves,
            IReadOnlyList<BlessingDefinition> blessings)
        {
            Archetypes = archetypes ?? Array.Empty<ArchetypeDefinition>();
            SuperMoves = superMoves ?? Array.Empty<SuperMoveDefinition>();
            Blessings = blessings ?? Array.Empty<BlessingDefinition>();

            for (int i = 0; i < Archetypes.Count; i++)
                _archetypesById[Archetypes[i].Id] = Archetypes[i];
            for (int i = 0; i < SuperMoves.Count; i++)
                _superMovesById[SuperMoves[i].Id] = SuperMoves[i];
            for (int i = 0; i < Blessings.Count; i++)
                _blessingsById[Blessings[i].Id] = Blessings[i];
        }

        public ArchetypeDefinition GetArchetype(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _archetypesById.TryGetValue(id, out var def) ? def : null;
        }

        public ArchetypeDefinition GetArchetype(ArchetypeId id)
        {
            return id switch
            {
                ArchetypeId.MalandroOrla => GetArchetype("malandro_orla"),
                ArchetypeId.Capoeirista => GetArchetype("capoeirista"),
                _ => null
            };
        }

        public SuperMoveDefinition GetSuperMove(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _superMovesById.TryGetValue(id, out var def) ? def : null;
        }

        public SuperMoveDefinition DefaultSharkAttack => GetSuperMove("shark_attack_meteoro");

        public BlessingDefinition GetBlessing(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _blessingsById.TryGetValue(id, out var def) ? def : null;
        }

        public BlessingDefinition GetBlessing(BlessingId id)
        {
            return id switch
            {
                BlessingId.PeitoDeAco => GetBlessing("bl_rec_01"),
                BlessingId.LevantamentoDeLetra => GetBlessing("bl_set_01"),
                BlessingId.ChapaVulcanica => GetBlessing("bl_atk_01"),
                BlessingId.PeixinhoFoguete => GetBlessing("bl_div_01"),
                _ => null
            };
        }

        public static ArchetypesBuildsConfig CreateDefault()
        {
            var archetypes = new List<ArchetypeDefinition>
            {
                new ArchetypeDefinition
                {
                    Id = "malandro_orla",
                    Name = "Malandro da Orla",
                    UnlockCostStars = 0,
                    Modifiers = new ArchetypeModifiers
                    {
                        MoveSpeedMult = 1.06f,
                        MagnusMult = 1.30f,
                        PerfectWindowMult = 1.00f,
                        PeixinhoCooldownMult = 1.00f,
                        PeixinhoReachMult = 1.00f
                    },
                    Special = new SpecialDefinition
                    {
                        Id = "letra_enganosa",
                        CooldownS = 10.0f,
                        PostNetDelayMs = 120,
                        LateralShiftM = 1.8f,
                        MaxInterceptZM = 2.6f,
                        SpikeSpeedMult = 1.0f
                    }
                },
                new ArchetypeDefinition
                {
                    Id = "capoeirista",
                    Name = "Capoeirista",
                    UnlockCostStars = 0,
                    Modifiers = new ArchetypeModifiers
                    {
                        MoveSpeedMult = 1.04f,
                        MagnusMult = 1.05f,
                        PerfectWindowMult = 1.00f,
                        PeixinhoCooldownMult = 0.82f,
                        PeixinhoReachMult = 1.18f
                    },
                    Special = new SpecialDefinition
                    {
                        Id = "meia_lua_aerea",
                        CooldownS = 11.0f,
                        MaxInterceptZM = 3.2f,
                        SpikeSpeedMult = 1.18f
                    }
                }
            };

            var supers = new List<SuperMoveDefinition>
            {
                new SuperMoveDefinition
                {
                    Id = "shark_attack_meteoro",
                    Name = "Shark Attack Meteoro",
                    GingaCost = 100,
                    SpeedMult = 1.45f,
                    HitstopMs = 180,
                    CraterRadiusM = 1.6f,
                    CraterDurationS = 6.0f,
                    CraterSlowMult = 0.60f,
                    HeroicDefenseGingaBonus = 25
                }
            };

            var blessings = new List<BlessingDefinition>
            {
                new BlessingDefinition
                {
                    Id = "bl_rec_01",
                    Slot = "reception",
                    Name = "Peito de Aço",
                    ExtraGingaOnPerfectReception = new[] { 6f, 10f, 15f }
                },
                new BlessingDefinition
                {
                    Id = "bl_set_01",
                    Slot = "set",
                    Name = "Levantamento de Letra",
                    ThirdTouchSpeedMult = new[] { 1.15f, 1.22f, 1.30f }
                },
                new BlessingDefinition
                {
                    Id = "bl_atk_01",
                    Slot = "attack",
                    Name = "Chapa Vulcânica",
                    KnockbackM = new[] { 1.0f, 1.5f, 2.0f }
                },
                new BlessingDefinition
                {
                    Id = "bl_div_01",
                    Slot = "dive",
                    Name = "Peixinho Foguete",
                    ReachMult = new[] { 1.15f, 1.25f, 1.35f },
                    RecoveryReductionMult = new[] { 0.80f, 0.65f, 0.50f }
                }
            };

            return new ArchetypesBuildsConfig(archetypes, supers, blessings);
        }
    }
}
