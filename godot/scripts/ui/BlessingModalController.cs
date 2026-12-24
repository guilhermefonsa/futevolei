using System;
using Ginga.Core;
using Ginga.Godot.Presentation;
using Godot;

namespace Ginga.Godot.UI
{
    /// <summary>
    /// Modal de Escolha de Bênção (1 de 3) do Vertical Slice (Paleta Stitch).
    /// Ao selecionar uma Bênção, permite jogar imediatamente o próximo set com a build ativa.
    /// </summary>
    public partial class BlessingModalController : Control
    {
        public event Action<BlessingId> BlessingConfirmed;

        private readonly (BlessingId Id, string Title, string Tag, string Desc)[] _catalog =
        {
            (BlessingId.PeitoDeAco, "Peito de Aço", "DEFESA • GINGA", "1º toque Perfeito concede +6 Barra de Ginga extra para acelerar o Shark Attack."),
            (BlessingId.LevantamentoDeLetra, "Levantamento de Letra", "SINERGIA • 2º TOQUE", "2º toque magnetiza o levantamento e dá +15% de velocidade no ataque seguinte."),
            (BlessingId.ChapaVulcanica, "Chapa Vulcânica", "ATAQUE • EXPLOSÃO", "Ataque com Timing Perfeito ganha +12% de velocidade explosiva cruzando a rede."),
            (BlessingId.PeixinhoFoguete, "Peixinho Foguete", "MOBILIDADE • MERGULHO", "Peixinho ganha +15% de alcance e -20% de tempo de recuperação na areia.")
        };

        private Label _titleLabel;
        private Label _subtitleLabel;
        private HBoxContainer _cardsRow;
        private Button _confirmButton;
        private BlessingId _selectedBlessing = BlessingId.None;
        private int _rotationOffset = 0;
        private ArchetypesBuildsConfig _buildsConfig;

        public void ApplyBuildsConfig(ArchetypesBuildsConfig buildsConfig)
        {
            _buildsConfig = buildsConfig;
        }

        public override void _Ready()
        {
            SetAnchorsPreset(LayoutPreset.FullRect);
            Visible = false;
            BuildLayout();
        }

        public void OpenForSetEnd(bool playerWon, int setNumber)
        {
            _selectedBlessing = BlessingId.None;
            _confirmButton.Disabled = true;

            _titleLabel.Text = playerWon
                ? $"VITÓRIA NO SET {setNumber}! ESCOLHA SUA BÊNÇÃO"
                : $"SET {setNumber} ENCERRADO — BÊNÇÃO DE REVANCHE";
            _subtitleLabel.Text = "Selecione 1 das 3 Bênçãos abaixo para equipar sua dupla no próximo set:";

            RebuildCards();
            Visible = true;
        }

        private void RebuildCards()
        {
            foreach (Node child in _cardsRow.GetChildren())
                child.QueueFree();

            for (int i = 0; i < 3; i++)
            {
                var item = _catalog[(_rotationOffset + i) % _catalog.Length];
                string displayTitle = _buildsConfig?.GetBlessing(item.Id)?.Name ?? item.Title;
                var btn = new Button
                {
                    CustomMinimumSize = new Vector2(270, 210),
                    ToggleMode = true,
                    Text = $"{displayTitle}\n[{item.Tag}]\n\n{item.Desc}"
                };
                btn.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                btn.AddThemeFontSizeOverride("font_size", 15);
                btn.AddThemeColorOverride("font_color", StitchPalette.WhiteLine);

                var normalStyle = new StyleBoxFlat
                {
                    BgColor = StitchPalette.SurfacePanel,
                    BorderColor = StitchPalette.SandGold,
                    BorderWidthLeft = 2,
                    BorderWidthRight = 2,
                    BorderWidthTop = 2,
                    BorderWidthBottom = 2,
                    CornerRadiusTopLeft = 12,
                    CornerRadiusTopRight = 12,
                    CornerRadiusBottomLeft = 12,
                    CornerRadiusBottomRight = 12,
                    ContentMarginLeft = 14,
                    ContentMarginRight = 14,
                    ContentMarginTop = 14,
                    ContentMarginBottom = 14
                };
                var pressedStyle = (StyleBoxFlat)normalStyle.Duplicate();
                pressedStyle.BorderColor = StitchPalette.CoralPrimary;
                pressedStyle.BorderWidthLeft = 4;
                pressedStyle.BorderWidthRight = 4;
                pressedStyle.BorderWidthTop = 4;
                pressedStyle.BorderWidthBottom = 4;
                pressedStyle.BgColor = new Color("2f223d");

                btn.AddThemeStyleboxOverride("normal", normalStyle);
                btn.AddThemeStyleboxOverride("hover", pressedStyle);
                btn.AddThemeStyleboxOverride("pressed", pressedStyle);

                BlessingId captured = item.Id;
                btn.Pressed += () => OnCardSelected(captured, btn);
                _cardsRow.AddChild(btn);
            }

            _rotationOffset = (_rotationOffset + 1) % _catalog.Length;
        }

        private void OnCardSelected(BlessingId id, Button chosen)
        {
            _selectedBlessing = id;
            foreach (Node child in _cardsRow.GetChildren())
            {
                if (child is Button b && b != chosen)
                    b.ButtonPressed = false;
            }
            chosen.ButtonPressed = true;
            _confirmButton.Disabled = false;
        }

        private void OnConfirmPressed()
        {
            if (_selectedBlessing == BlessingId.None)
                return;
            Visible = false;
            BlessingConfirmed?.Invoke(_selectedBlessing);
        }

        private void BuildLayout()
        {
            // Fundo escurecido
            var backdrop = new ColorRect { Color = new Color(0.08f, 0.06f, 0.12f, 0.82f) };
            backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(backdrop);

            // Caixa central
            var panel = new Panel();
            panel.SetAnchorsPreset(LayoutPreset.Center);
            panel.OffsetLeft = -460;
            panel.OffsetRight = 460;
            panel.OffsetTop = -220;
            panel.OffsetBottom = 220;
            panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = StitchPalette.SurfaceDark,
                BorderColor = StitchPalette.CoralPrimary,
                BorderWidthLeft = 3,
                BorderWidthRight = 3,
                BorderWidthTop = 3,
                BorderWidthBottom = 3,
                CornerRadiusTopLeft = 16,
                CornerRadiusTopRight = 16,
                CornerRadiusBottomLeft = 16,
                CornerRadiusBottomRight = 16
            });
            AddChild(panel);

            var margin = new MarginContainer();
            margin.SetAnchorsPreset(LayoutPreset.FullRect);
            margin.AddThemeConstantOverride("margin_left", 24);
            margin.AddThemeConstantOverride("margin_right", 24);
            margin.AddThemeConstantOverride("margin_top", 20);
            margin.AddThemeConstantOverride("margin_bottom", 20);
            panel.AddChild(margin);

            var rootBox = new VBoxContainer();
            rootBox.AddThemeConstantOverride("separation", 16);
            margin.AddChild(rootBox);

            _titleLabel = new Label
            {
                Text = "ESCOLHA SUA BÊNÇÃO (1 DE 3)",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _titleLabel.AddThemeFontSizeOverride("font_size", 26);
            _titleLabel.AddThemeColorOverride("font_color", StitchPalette.TimingPerfect);
            rootBox.AddChild(_titleLabel);

            _subtitleLabel = new Label
            {
                Text = "Selecione 1 das 3 Bênçãos abaixo:",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _subtitleLabel.AddThemeFontSizeOverride("font_size", 15);
            _subtitleLabel.AddThemeColorOverride("font_color", StitchPalette.SandLight);
            rootBox.AddChild(_subtitleLabel);

            _cardsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            _cardsRow.AddThemeConstantOverride("separation", 18);
            rootBox.AddChild(_cardsRow);

            _confirmButton = new Button
            {
                Text = "JOGAR PRÓXIMO SET COM A BUILD",
                CustomMinimumSize = new Vector2(360, 48),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                Disabled = true
            };
            _confirmButton.AddThemeFontSizeOverride("font_size", 17);
            _confirmButton.AddThemeColorOverride("font_color", StitchPalette.SurfaceDark);
            _confirmButton.AddThemeStyleboxOverride("normal", new StyleBoxFlat
            {
                BgColor = StitchPalette.CoralPrimary,
                CornerRadiusTopLeft = 10,
                CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10,
                CornerRadiusBottomRight = 10
            });
            _confirmButton.Pressed += OnConfirmPressed;
            rootBox.AddChild(_confirmButton);
        }
    }
}
