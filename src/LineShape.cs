using System;
using SFML.Graphics;
using SFML.System;

namespace MMXOnline;

public class LineShape : IDrawable {
	public Vertex[] vertices;
	public float thickness = 1;
	public Color color = Color.Black;

	public LineShape(Vector2f point1, Vector2f point2, Color color, float thickness) {
		this.color = color;
		this.thickness = thickness;

		Vector2f direction = point2 - point1;
		Vector2f unitDirection = direction / MathF.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
		Vector2f unitPerpendicular = new Vector2f(-unitDirection.Y, unitDirection.X);

		Vector2f offset = (thickness / 2.0f) * unitPerpendicular;

		Vector2f ul  = point1 + offset;
		Vector2f ur = point2 + offset;
		Vector2f dl  = point1 - offset;
		Vector2f dr  = point2 - offset;

		vertices = new Vertex[6];
		vertices[0].Position = ul;
		vertices[1].Position = ur;
		vertices[2].Position = dl;
		vertices[3].Position = dl;
		vertices[4].Position = dr;
		vertices[5].Position = ur;

		for (int i = 0; i < vertices.Length; ++i) {
			vertices[i].Color = color;
		}
	}

	public void Draw(IRenderTarget target, RenderStates states) {
		target.Draw(vertices, PrimitiveType.Triangles);
	}
}
