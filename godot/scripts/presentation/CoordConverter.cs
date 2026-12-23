using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Conversão determinística entre o espaço lógico do Ginga.Core
    /// (X = comprimento da quadra, Y = largura, Z = altura)
    /// e o espaço 3D da Godot (X = esquerda/direita, Y = altura, Z = profundidade).
    /// </summary>
    public static class CoordConverter
    {
        public static Vector3 ToGodot(Vec3 corePos)
        {
            return new Vector3(corePos.X, corePos.Z, -corePos.Y);
        }

        public static Vector3 ToGodotGround(Vec2 coreXY, float yOffset = 0f)
        {
            return new Vector3(coreXY.X, yOffset, -coreXY.Y);
        }
    }
}
