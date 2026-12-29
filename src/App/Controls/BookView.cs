using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using App.Services;

using Core.Rulebook;

namespace App.Controls;

public class BookView : Control
{
    private BookPainter? _painter;
    private BookPictures? _pictures;
    private BookLook? _look;

    public void Show(BookPainter painter, BookPictures? pictures, BookLook? look)
    {
        _painter = painter;
        _pictures = pictures;
        _look = look;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_painter is not null && _pictures is not null && _look is not null)
        {
            context.Custom(new BookDrawOperation(new Rect(Bounds.Size), _painter, _pictures, _look));
        }
    }
}
