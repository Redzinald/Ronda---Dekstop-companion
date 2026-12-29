using Avalonia.Media.Imaging;

using Core.NoGravity;

namespace App.Controls;

public record FloatLook(Bitmap Sheet, FloatPicture Picture, FloatPose Pose, IReadOnlyList<DustSpeck> Dust);
