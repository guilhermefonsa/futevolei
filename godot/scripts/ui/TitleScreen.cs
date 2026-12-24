using Godot;
using System;

namespace Ginga.Godot.UI
{
    public partial class TitleScreen : Control
    {
        public const string LocalModeKey = "ginga_local_duo";
        private readonly Color _plum = new("211329"), _ivory = new("fff4d9"), _sun = new("ffca36");
        private readonly Button[] _items = new Button[4];
        private readonly Control _page = new Control { Size = new Vector2(1280,720) };
        private readonly SystemFont _font = new SystemFont {
            FontNames = new[] {"Arial Black", "DejaVu Sans", "Arial"}, FontWeight = 900, FontItalic = true
        };
        private bool _options;
        private Label _tagline;

        public override void _Ready()
        {
            AddChild(_page);
            Picture("orla", 0, 0, 1280, 720);
            Picture("logo", 42, 16, 425, 283);
            _tagline = new Label {
                Text = "Um levanta, o outro inventa.", Position = new Vector2(24, 302),
                Size = new Vector2(440, 36), HorizontalAlignment = HorizontalAlignment.Center
            };
            _tagline.AddThemeFontOverride("font", _font);
            _tagline.AddThemeFontSizeOverride("font_size", 21);
            _tagline.AddThemeColorOverride("font_color", _ivory);
            _tagline.AddThemeColorOverride("font_outline_color", _plum);
            _tagline.AddThemeConstantOverride("outline_size", 8);
            _page.AddChild(_tagline);
            for (int i = 0; i < _items.Length; ++i)
            {
                int slot = i;
                var b = new Button {
                    Name = "Choice" + i, Position = new Vector2(66, 361 + 73*i),
                    Size = new Vector2(315, 60), Flat = true, MouseDefaultCursorShape = CursorShape.PointingHand
                };
                _items[i] = b;
                _page.AddChild(b);
                foreach (string style in new[] {"normal", "focus", "hover", "pressed", "hover_pressed", "disabled"})
                    b.AddThemeStyleboxOverride(style, new StyleBoxEmpty());
                b.AddThemeFontOverride("font", _font);
                b.AddThemeFontSizeOverride("font_size", 22);
                // O texto nativo mantém o nome acessível. Paint desenha a versão visível.
                foreach (string state in new[] {"font_color", "font_hover_color", "font_focus_color",
                    "font_pressed_color", "font_hover_pressed_color"})
                    b.AddThemeColorOverride(state, Colors.Transparent);
                b.Draw += () => Paint(b);
                b.MouseEntered += () => b.GrabFocus();
                b.FocusEntered += () => b.QueueRedraw();
                b.FocusExited += () => b.QueueRedraw();
                b.Pressed += () => SelectItem(slot);
            }
            for (int i = 0; i < 4; i++)
            {
                _items[i].FocusNeighborTop = _items[i].GetPathTo(_items[(i+3)%4]);
                _items[i].FocusNeighborBottom = _items[i].GetPathTo(_items[(i+1)%4]);
            }
            Resized += Fit;
            Fit();
            Refresh();
            _items[0].GrabFocus();
        }

        private void Fit()
        {
            float scale = Mathf.Min(Size.X/1280f, Size.Y/720f);
            _page.Scale = Vector2.One * scale;
            _page.Position = (Size - _page.Size * scale) / 2;
        }

        private void Picture(string name, int x, int y, int width, int height)
        {
            _page.AddChild(new TextureRect {
                Texture = GD.Load<Texture2D>($"res://art/title/{name}.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Position = new Vector2(x,y), Size = new Vector2(width,height),
                MouseFilter = MouseFilterEnum.Ignore
            });
        }

        private void Paint(Button b)
        {
            bool active = b.HasFocus();
            Color ink = active ? _plum : _ivory;
            float w = b.Size.X;
            b.DrawColoredPolygon(new Vector2[] {new(6,3),new(w+7,0),new(w-5,62),new(-9,64)}, _plum);
            b.DrawColoredPolygon(new Vector2[] {new(10,4),new(w+2,4),new(w-10,56),new(-3,58)},
                active ? _sun : _plum);
            if (active)
            {
                b.DrawColoredPolygon(new Vector2[] {new(-24,15),new(-4,30),new(-28,46)}, _plum);
                b.DrawColoredPolygon(new Vector2[] {new(-23,20),new(-10,30),new(-26,40)}, _sun);
            }
            b.DrawString(_font,new Vector2(0,38),b.Text,HorizontalAlignment.Center,w,22,ink);
        }

        private void Refresh()
        {
            bool windowed = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed;
            string[] labels = _options
                ? new[] {windowed ? "TELA CHEIA" : "MODO JANELA",
                    AudioServer.IsBusMute(0) ? "ATIVAR SOM" : "SILENCIAR", "CONTROLES", "VOLTAR"}
                : new[] {"JOGAR SOLO", "DUPLA LOCAL", "OPÇÕES", "SAIR"};
            for (int i=0; i<4; ++i)
            {
                _items[i].Text = labels[i];
                _items[i].QueueRedraw();
            }
        }

        private void SelectItem(int index)
        {
            if (_options)
            {
                if (index == 0)
                    DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed
                        ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
                if (index == 1) AudioServer.SetBusMute(0, !AudioServer.IsBusMute(0));
                if (index == 2)
                {
                    var dialog = new AcceptDialog {
                        Title = "Controles", OkButtonText = "Voltar",
                        DialogText = "P1   WASD para mover · J ou Espaço para tocar\nK para atacar · L para o Peixinho\n\nP2   Setas e teclado numérico\nF2   Alternar entre parceiro IA e dupla local"
                    };
                    AddChild(dialog);
                    dialog.Confirmed += dialog.QueueFree;
                    dialog.Canceled += dialog.QueueFree;
                    dialog.PopupCentered();
                }
                if (index == 3) { _options = false; _items[2].GrabFocus(); }
            }
            else if (index < 2)
            {
                var tree = GetTree();
                tree.SetMeta(LocalModeKey, index == 1);
                if (tree.ChangeSceneToFile("res://scenes/MainMatch.tscn") != Error.Ok)
                {
                    tree.RemoveMeta(LocalModeKey);
                    _tagline.Text = "Não foi possível iniciar a partida.";
                }
                return;
            }
            else if (index == 2) { _options = true; _items[0].GrabFocus(); }
            else GetTree().Quit();
            Refresh();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (_options && e.IsActionPressed("ui_cancel")) SelectItem(3);
        }
    }
}
