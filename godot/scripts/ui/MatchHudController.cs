using Ginga.Core;
using Ginga.Godot.Presentation;
using Godot;

namespace Ginga.Godot.UI
{
    /// <summary>
    /// HUD de partida (Paleta Stitch): placar 7 pts, Barra de Ginga 0-100,
    /// contador de 3 toques, banner de timing/eventos, modo 1P+IA / 2P Co-op e controles.
    /// </summary>
    public partial class MatchHudController : Control
    {
        private Label _scoreLabel;
        private Label _metaLabel;
        private Label _touchesLabel;
        private ProgressBar _gingaBar;
        private Label _gingaLabel;
        private Label _bannerLabel;
        private Label _servePromptLabel;
        private float _bannerTimer;
        private ArchetypesBuildsConfig _buildsConfig;

        public void ApplyBuildsConfig(ArchetypesBuildsConfig buildsConfig)
        {
            _buildsConfig = buildsConfig;
        }

        public override void _Ready()
        {
            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;
            BuildHudLayout();
        }

        public override void _Process(double delta)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Mathf.Max(0f, _bannerTimer - (float)delta);
                if (_bannerLabel != null)
                    _bannerLabel.Visible = _bannerTimer > 0f;
            }
        }

        public void SyncState(WorldState state, int setNumber, bool isTwoPlayerLocal)
        {
            if (_scoreLabel != null)
                _scoreLabel.Text = $"ORLA   {state.ScoreLeft}  ×  {state.ScoreRight}   RIVAIS";

            if (_metaLabel != null)
            {
                string mode = isTwoPlayerLocal ? "2P CO-OP LOCAL (F2)" : "1P + PARCEIRO IA (F2)";
                string blessing = FormatBlessingName(state.Players[0].EquippedBlessing);
                _metaLabel.Text = $"SET {setNumber}  •  {mode}  •  BUILD: {blessing}";
            }

            if (_touchesLabel != null)
            {
                int t = state.Ball.TouchesOnCurrentSide;
                string pips = $"{(t >= 1 ? "●" : "○")} {(t >= 2 ? "●" : "○")} {(t >= 3 ? "●" : "○")}";
                string side = state.Ball.Position.X <= 0f ? "SEU LADO" : "LADO RIVAL";
                _touchesLabel.Text = $"TOQUES ({side}): {pips}";
            }

            if (_gingaBar != null)
                _gingaBar.Value = state.GingaLeft;

            if (_gingaLabel != null)
            {
                if (state.GingaLeft >= 100)
                {
                    _gingaLabel.Text = "GINGA 100/100 — SHARK ATTACK PRONTO! [I / Y]";
                    _gingaLabel.AddThemeColorOverride("font_color", StitchPalette.TimingPerfect);
                }
                else
                {
                    _gingaLabel.Text = $"BARRA DE GINGA: {state.GingaLeft}/100";
                    _gingaLabel.AddThemeColorOverride("font_color", StitchPalette.WhiteLine);
                }
            }

            if (_servePromptLabel != null)
            {
                bool waitingHumanServe = !state.SetFinished
                    && state.Ball.Phase == BallPhase.ServeReady
                    && state.ServingTeam == TeamSide.Left;
                _servePromptLabel.Visible = waitingHumanServe;
            }
        }

        public void ShowBanner(string text, Color color, float durationS = 1.15f)
        {
            if (_bannerLabel == null)
                return;
            _bannerLabel.Text = text;
            _bannerLabel.AddThemeColorOverride("font_color", color);
            _bannerLabel.Visible = true;
            _bannerTimer = durationS;
        }

        private void BuildHudLayout()
        {
            // Painel superior central (Placar + Meta + Toques)
            var topPanel = CreateStyledPanel(StitchPalette.SurfaceDark, StitchPalette.CoralPrimary);
            topPanel.SetAnchorsPreset(LayoutPreset.CenterTop);
            topPanel.OffsetLeft = -270;
            topPanel.OffsetRight = 270;
            topPanel.OffsetTop = 14;
            topPanel.OffsetBottom = 112;
            AddChild(topPanel);

            var topBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            topBox.SetAnchorsPreset(LayoutPreset.FullRect);
            topPanel.AddChild(topBox);

            _scoreLabel = CreateLabel("ORLA   0  ×  0   RIVAIS", 28, StitchPalette.WhiteLine);
            topBox.AddChild(_scoreLabel);

            _metaLabel = CreateLabel("SET 1  •  1P + PARCEIRO IA (F2)  •  BUILD: Nenhuma", 13, StitchPalette.SandGold);
            topBox.AddChild(_metaLabel);

            _touchesLabel = CreateLabel("TOQUES (SEU LADO): ○ ○ ○", 14, StitchPalette.OceanTurquoise);
            topBox.AddChild(_touchesLabel);

            // Banner de feedback de timing / eventos
            _bannerLabel = CreateLabel("", 30, StitchPalette.TimingPerfect);
            _bannerLabel.SetAnchorsPreset(LayoutPreset.CenterTop);
            _bannerLabel.OffsetLeft = -320;
            _bannerLabel.OffsetRight = 320;
            _bannerLabel.OffsetTop = 128;
            _bannerLabel.OffsetBottom = 178;
            _bannerLabel.Visible = false;
            AddChild(_bannerLabel);

            // Prompt de Saque
            _servePromptLabel = CreateLabel("SEU SAQUE! Pressione [ESPAÇO] ou [J] para sacar", 20, StitchPalette.TimingPerfect);
            _servePromptLabel.SetAnchorsPreset(LayoutPreset.CenterBottom);
            _servePromptLabel.OffsetLeft = -300;
            _servePromptLabel.OffsetRight = 300;
            _servePromptLabel.OffsetTop = -132;
            _servePromptLabel.OffsetBottom = -96;
            _servePromptLabel.Visible = false;
            AddChild(_servePromptLabel);

            // Painel inferior esquerdo: Barra de Ginga
            var gingaPanel = CreateStyledPanel(StitchPalette.SurfaceDark, StitchPalette.SandGold);
            gingaPanel.SetAnchorsPreset(LayoutPreset.BottomLeft);
            gingaPanel.OffsetLeft = 18;
            gingaPanel.OffsetRight = 418;
            gingaPanel.OffsetTop = -84;
            gingaPanel.OffsetBottom = -16;
            AddChild(gingaPanel);

            var gingaMargin = new MarginContainer();
            gingaMargin.SetAnchorsPreset(LayoutPreset.FullRect);
            gingaMargin.AddThemeConstantOverride("margin_left", 12);
            gingaMargin.AddThemeConstantOverride("margin_right", 12);
            gingaMargin.AddThemeConstantOverride("margin_top", 8);
            gingaMargin.AddThemeConstantOverride("margin_bottom", 8);
            gingaPanel.AddChild(gingaMargin);

            var gingaBox = new VBoxContainer();
            gingaMargin.AddChild(gingaBox);

            _gingaLabel = CreateLabel("BARRA DE GINGA: 0/100", 14, StitchPalette.WhiteLine, HorizontalAlignment.Left);
            gingaBox.AddChild(_gingaLabel);

            _gingaBar = new ProgressBar
            {
                MinValue = 0,
                MaxValue = 100,
                Value = 0,
                ShowPercentage = false,
                CustomMinimumSize = new Vector2(0, 22)
            };
            var fillStyle = new StyleBoxFlat { BgColor = StitchPalette.CoralPrimary, CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4 };
            var bgStyle = new StyleBoxFlat { BgColor = StitchPalette.SurfacePanel, CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4 };
            _gingaBar.AddThemeStyleboxOverride("fill", fillStyle);
            _gingaBar.AddThemeStyleboxOverride("background", bgStyle);
            gingaBox.AddChild(_gingaBar);

            // Painel inferior direito: Legenda de controles
            var helpPanel = CreateStyledPanel(StitchPalette.SurfaceDark, StitchPalette.OceanTurquoise);
            helpPanel.SetAnchorsPreset(LayoutPreset.BottomRight);
            helpPanel.OffsetLeft = -490;
            helpPanel.OffsetRight = -18;
            helpPanel.OffsetTop = -74;
            helpPanel.OffsetBottom = -16;
            AddChild(helpPanel);

            var helpLabel = CreateLabel(
                "P1: WASD Mover • J/Espaço Toque • K Chapa • L/Shift Peixinho • U Especial • I Super\nPings IA: Q \"Sobe!\" • E \"Solta!\"   |   P2 Local (F2): Setas + Numpad 0-4",
                12,
                StitchPalette.SandLight);
            helpLabel.SetAnchorsPreset(LayoutPreset.FullRect);
            helpPanel.AddChild(helpLabel);
        }

        private static Panel CreateStyledPanel(Color bg, Color border)
        {
            var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            var style = new StyleBoxFlat
            {
                BgColor = new Color(bg.R, bg.G, bg.B, 0.90f),
                BorderColor = border,
                BorderWidthLeft = 2,
                BorderWidthRight = 2,
                BorderWidthTop = 2,
                BorderWidthBottom = 2,
                CornerRadiusTopLeft = 10,
                CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10,
                CornerRadiusBottomRight = 10
            };
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }

        private static Label CreateLabel(string text, int fontSize, Color color, HorizontalAlignment align = HorizontalAlignment.Center)
        {
            var lbl = new Label
            {
                Text = text,
                HorizontalAlignment = align,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore
            };
            lbl.AddThemeFontSizeOverride("font_size", fontSize);
            lbl.AddThemeColorOverride("font_color", color);
            return lbl;
        }

        private string FormatBlessingName(BlessingId id)
        {
            string configured = _buildsConfig?.GetBlessing(id)?.Name;
            if (!string.IsNullOrWhiteSpace(configured))
                return configured;

            return id switch
            {
                BlessingId.PeitoDeAco => "Peito de Aço",
                BlessingId.LevantamentoDeLetra => "Levantamento de Letra",
                BlessingId.ChapaVulcanica => "Chapa Vulcânica",
                BlessingId.PeixinhoFoguete => "Peixinho Foguete",
                _ => "Nenhuma"
            };
        }
    }
}
