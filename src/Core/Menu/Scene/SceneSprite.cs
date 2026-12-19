namespace Core.Menu.Scene;

public record SceneSprite(ScenePicture Picture, int Frame, int X, int Y, int Width, int Height, double Opacity = 1) : SceneDraw(X, Y, Width, Height);
