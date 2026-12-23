using Ginga.Core;
using Ginga.Godot.UI;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Orquestrador da camada Godot 4: captura InputMap (1P+IA ou 2P Co-op Local),
    /// avança a simulação determinística Ginga.Core a 120 Hz e sincroniza quadra,
    /// jogadores, bola/Anel de Timing, screen shake, HUD e Modal de Bênçãos.
    /// </summary>
    public partial class MatchRunner : Node3D
    {
        [Export] public NodePath CameraPath { get; set; } = "../Camera3D";
        [Export] public NodePath CourtPath { get; set; } = "../Court25D";
        [Export] public NodePath BallViewPath { get; set; } = "../BallActor";
        [Export] public NodePath HudPath { get; set; } = "../UILayer/MatchHUD";
        [Export] public NodePath BlessingModalPath { get; set; } = "../UILayer/BlessingModal";

        private MatchSimulation _sim;
        private readonly InputFrame[] _inputs = new InputFrame[4];
        private readonly PlayerView[] _playerViews = new PlayerView[4];

        private Camera3D _camera;
        private Vector3 _cameraBasePos;
        private CourtView _courtView;
        private BallAndTimingView _ballView;
        private MatchHudController _hud;
        private BlessingModalController _blessingModal;

        private bool _isTwoPlayerLocal = false;
        private int _setNumber = 1;
        private float _enemyServeDelay = 0f;
        private float _shakeTimer = 0f;
        private float _shakeIntensity = 0f;
        private bool _modalOpen = false;

        public override void _Ready()
        {
            _sim = new MatchSimulation();

            _camera = GetNodeOrNull<Camera3D>(CameraPath);
            if (_camera != null)
                _cameraBasePos = _camera.Position;

            _courtView = GetNodeOrNull<CourtView>(CourtPath);
            _ballView = GetNodeOrNull<BallAndTimingView>(BallViewPath);
            _hud = GetNodeOrNull<MatchHudController>(HudPath);
            _blessingModal = GetNodeOrNull<BlessingModalController>(BlessingModalPath);

            if (_blessingModal != null)
                _blessingModal.BlessingConfirmed += OnBlessingConfirmed;

            // Localiza os 4 nós PlayerActor irmãos (P0..P3)
            var parent = GetParent();
            for (int i = 0; i < 4; i++)
                _playerViews[i] = parent.GetNodeOrNull<PlayerView>($"PlayerActor_{i}");

            SyncViews(0f, default);
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;

            // Alternar entre 1P + Parceiro IA e 2P Co-op Local via F2
            if (Input.IsActionJustPressed("toggle_coop_mode"))
            {
                _isTwoPlayerLocal = !_isTwoPlayerLocal;
                _sim.State.Players[1].IsAI = !_isTwoPlayerLocal;
                _hud?.ShowBanner(
                    _isTwoPlayerLocal ? "MODO 2P CO-OP LOCAL ATIVO!" : "MODO 1P + PARCEIRO IA ATIVO!",
                    StitchPalette.OceanTurquoise,
                    1.4f);
            }

            if (_modalOpen)
            {
                UpdateCameraShake(dt);
                return;
            }

            // Captura inputs de P1 e P2 (ou Parceiro IA) e IA Inimiga
            _inputs[0] = ReadPlayerInput("p1_", readPings: true);
            _inputs[1] = _isTwoPlayerLocal
                ? ReadPlayerInput("p2_", readPings: false)
                : PartnerAI.ComputePartnerInput(_sim.State, 1, 0, _sim.Config);
            _inputs[2] = PartnerAI.ComputeEnemyInput(_sim.State, 2, 3, _sim.Config);
            _inputs[3] = PartnerAI.ComputeEnemyInput(_sim.State, 3, 2, _sim.Config);

            // Controle de Saque (interativo para Dupla Jogadora, automático breve para Rivais)
            HandleServePhase(dt);

            // Avança 1 tick determinístico (project.godot: physics_ticks_per_second = 120)
            _sim.Step(_inputs);
            var ev = _sim.LastEvents;

            HandleJuiceAndEvents(ev);
            SyncViews(dt, ev);
            UpdateCameraShake(dt);
        }

        private void HandleServePhase(float dt)
        {
            if (_sim.State.Ball.Phase != BallPhase.ServeReady || _sim.State.SetFinished)
            {
                _enemyServeDelay = 0f;
                return;
            }

            if (_sim.State.ServingTeam == TeamSide.Left)
            {
                if (_inputs[0].TouchPressed || _inputs[0].AttackPressed)
                {
                    _sim.LaunchDefaultServe(TeamSide.Left, _inputs[0].Move.Y);
                    _hud?.ShowBanner("SAQUE!", StitchPalette.SandGold, 0.7f);
                }
            }
            else
            {
                _enemyServeDelay += dt;
                if (_enemyServeDelay >= 0.85f)
                {
                    _enemyServeDelay = 0f;
                    _sim.LaunchDefaultServe(TeamSide.Right, 0.25f);
                }
            }
        }

        private void HandleJuiceAndEvents(MatchStepEvents ev)
        {
            if (ev.SharkAttackLaunched)
            {
                TriggerShake(0.28f, 0.32f);
                _hud?.ShowBanner("SHARK ATTACK METEORO!", StitchPalette.CoralPrimary, 1.35f);
            }
            else if (ev.HeroicDefense)
            {
                TriggerShake(0.22f, 0.24f);
                _hud?.ShowBanner("DEFESA HEROICA! +25 GINGA", StitchPalette.TimingPerfect, 1.35f);
            }
            else if (ev.TouchOccurred && ev.TouchTeam == TeamSide.Left)
            {
                switch (ev.TouchGrade)
                {
                    case TimingGrade.Perfect:
                        TriggerShake(0.08f, 0.09f);
                        _hud?.ShowBanner("PERFEITO!", StitchPalette.TimingPerfect, 0.75f);
                        break;
                    case TimingGrade.Good:
                        _hud?.ShowBanner("BOM!", StitchPalette.TimingGood, 0.55f);
                        break;
                    case TimingGrade.Poor:
                        _hud?.ShowBanner("NO LIMITE!", StitchPalette.TimingPoor, 0.55f);
                        break;
                }
            }

            if (ev.NetTapeHit)
                _hud?.ShowBanner("BOLA NA FITA! SEGUE O JOGO!", StitchPalette.CoralSoft, 0.9f);

            if (ev.PointScored)
            {
                TriggerShake(0.18f, 0.16f);
                string msg = ev.PointWinner == TeamSide.Left ? "PONTO DA ORLA!" : "PONTO DOS RIVAIS!";
                Color col = ev.PointWinner == TeamSide.Left ? StitchPalette.TimingPerfect : StitchPalette.CoralPrimary;
                _hud?.ShowBanner(msg, col, 1.1f);
            }

            if (ev.SetJustFinished)
            {
                _modalOpen = true;
                bool playerWon = _sim.State.SetWinner == TeamSide.Left;
                _blessingModal?.OpenForSetEnd(playerWon, _setNumber);
            }
        }

        private void SyncViews(float dt, MatchStepEvents ev)
        {
            var state = _sim.State;

            _courtView?.SyncCraters(state.Craters, ev.NetTapeHit, dt);

            var prediction = BallPhysics.PredictLanding(state.Ball, _sim.Config, _sim.Modifiers);
            _ballView?.SyncState(state.Ball, prediction, _sim.Config);

            for (int i = 0; i < 4; i++)
            {
                if (_playerViews[i] == null)
                    continue;
                string ping = "";
                if (i == 0)
                {
                    if (state.PingSoltaTimerS > 0f) ping = "SOLTA!";
                    else if (state.PingSobeTimerS > 0f) ping = "SOBE!";
                }
                _playerViews[i].SyncState(state.Players[i], ping);
            }

            _hud?.SyncState(state, _setNumber, _isTwoPlayerLocal);
        }

        private void OnBlessingConfirmed(BlessingId chosen)
        {
            _setNumber++;
            _sim.ApplyBlessingToTeam(TeamSide.Left, chosen);
            _sim.StartNextSet(keepBlessings: true, p2IsHuman: _isTwoPlayerLocal);
            _modalOpen = false;
            _hud?.ShowBanner($"SET {_setNumber} — BUILD ATIVA!", StitchPalette.TimingPerfect, 1.3f);
            SyncViews(0f, default);
        }

        private static InputFrame ReadPlayerInput(string prefix, bool readPings)
        {
            float x = Input.GetAxis(prefix + "move_left", prefix + "move_right");
            // No Core: +Y é fundo da quadra (cima da tela), -Y é frente (baixo da tela)
            float y = Input.GetAxis(prefix + "move_down", prefix + "move_up");

            return new InputFrame
            {
                Move = new Vec2(x, y),
                TouchPressed = Input.IsActionJustPressed(prefix + "touch"),
                AttackPressed = Input.IsActionJustPressed(prefix + "attack"),
                DivePressed = Input.IsActionJustPressed(prefix + "dive"),
                SuperPressed = Input.IsActionJustPressed(prefix + "super"),
                PingSobe = readPings && Input.IsActionJustPressed("p1_ping_sobe"),
                PingSolta = readPings && Input.IsActionJustPressed("p1_ping_solta")
            };
        }

        private void TriggerShake(float duration, float intensity)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        private void UpdateCameraShake(float dt)
        {
            if (_camera == null)
                return;

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float ox = (float)GD.RandRange(-_shakeIntensity, _shakeIntensity);
                float oy = (float)GD.RandRange(-_shakeIntensity, _shakeIntensity);
                _camera.Position = _cameraBasePos + new Vector3(ox, oy, 0f);
            }
            else
            {
                _camera.Position = _cameraBasePos;
                _shakeIntensity = 0f;
            }
        }
    }
}
