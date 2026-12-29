using Core.Settings;
using Core.Sound;

namespace Core.Rulebook;

public class BookShow(RondaSettings settings, TimeProvider time, Random random)
{
    private const double TagLoudnessOnClose = 0.6;
    private const double PageLoudnessInAJump = 0.75;
    private const int TagHitsOnCollarFrame = 4;

    private readonly BookScraps _scraps = new(random);
    private BookPart? _part;
    private int _frame;
    private int _page;
    private IReadOnlyList<int> _spreads = [];
    private BookCommand? _remembered;
    private bool _picturesAreReady;
    private int _openVersion = random.Next(settings.BookOpenRunUps.Count);
    private int _closeVersion = random.Next(settings.BookCloseRunUps.Count);
    private long _seenAt;
    private TimeSpan _owed;

    public event Action? Opened;

    public event Action<BookSound>? Sounded;

    public bool IsOpen => _part is not null;

    public bool IsMoving => _part is not (null or BookPart.Reading);

    public bool CatchesClicks => _part is BookPart.Open or BookPart.Reading or BookPart.Turn or BookPart.Close;

    public BookLook? Look => _part is not { } part
        ? null
        : new BookLook(part, _frame, _page) { Spreads = _spreads, Bite = part == BookPart.Eaten ? BiteAt(_frame) : null, Scraps = _scraps.Shown };

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        _page = 0;
        _remembered = null;
        _picturesAreReady = false;
        _scraps.Clear();
        StartClock();
        Begin(BookPart.Press);
        Opened?.Invoke();
    }

    public void PicturesAreReady()
    {
        _picturesAreReady = true;
    }

    public BookCommand? CommandAt(double windowX, double windowY)
    {
        return _part is BookPart.Reading or BookPart.Turn ? BookLayout.CommandAt(windowX, windowY, _page) : null;
    }

    public void Do(BookCommand command)
    {
        if (_part == BookPart.Turn)
        {
            _remembered = command;
        }
        else if (_part == BookPart.Reading)
        {
            StartClock();
            Obey(command);
        }
    }

    public bool Advance()
    {
        TimeSpan passed = time.GetElapsedTime(_seenAt);
        _seenAt = time.GetTimestamp();
        _owed += passed < settings.BookCatchUpAtMost ? passed : settings.BookCatchUpAtMost;
        while (IsMoving && _owed >= settings.TickInterval)
        {
            _owed -= settings.TickInterval;
            Step();
        }

        return IsMoving;
    }

    private void StartClock()
    {
        _seenAt = time.GetTimestamp();
        _owed = TimeSpan.Zero;
    }

    private void Obey(BookCommand command)
    {
        int to = command.Move switch
        {
            BookMove.Next => _page + 1,
            BookMove.Previous => _page - 1,
            _ => command.Page,
        };

        if (command.Move == BookMove.Close || to > BookLayout.LastPage)
        {
            Begin(BookPart.Close);
        }
        else if (to >= 0 && to != _page)
        {
            _spreads = SpreadsTo(to);
            Begin(BookPart.Turn);
        }
    }

    private IReadOnlyList<int> SpreadsTo(int to)
    {
        int turns = Math.Min(settings.BookTurnsAtMost, Math.Abs(to - _page));
        return [.. Enumerable.Range(0, turns + 1).Select(i => (int)Math.Round(_page + ((to - _page) * i / (double)turns)))];
    }

    private void Begin(BookPart part)
    {
        _part = part;
        _frame = 0;
        PlayFrame();
    }

    private void Step()
    {
        if (_part == BookPart.Press && _frame + 1 >= settings.BookPressFrames && !_picturesAreReady)
        {
            return;
        }

        if (IsLastFrame())
        {
            FinishPart();
        }
        else
        {
            _frame++;
            PlayFrame();
        }
    }

    private bool IsLastFrame()
    {
        int next = _frame + 1;
        return _part switch
        {
            BookPart.Press => next >= settings.BookPressFrames,
            BookPart.Drop => next >= settings.BookFallFrames + settings.BookSettleFrames + settings.BookWaitFrames,
            BookPart.Open => next >= settings.BookOpenFrames + settings.BookCollarFrames,
            BookPart.Turn => next >= settings.BookTurnFrames + ((_spreads.Count - 2) * settings.BookTurnStaggerFrames),
            BookPart.Close => next >= settings.BookCollarGoesFrames + settings.BookCloseFrames + settings.BookClosedFrames,
            _ => _scraps.AreGone && BiteAt(next) is { } bite && bite.Number == BookLayout.Bites.Count && bite.Frame > settings.BookTagFrames,
        };
    }

    private void FinishPart()
    {
        switch (_part)
        {
            case BookPart.Press:
                Begin(BookPart.Drop);
                break;
            case BookPart.Drop:
                Begin(BookPart.Open);
                break;
            case BookPart.Open:
                Begin(BookPart.Reading);
                break;
            case BookPart.Turn:
                _page = _spreads[^1];
                Begin(BookPart.Reading);
                if (_remembered is { } command)
                {
                    _remembered = null;
                    Obey(command);
                }

                break;
            case BookPart.Close:
                Begin(BookPart.Eaten);
                break;
            default:
                _part = null;
                break;
        }
    }

    private void PlayFrame()
    {
        switch (_part)
        {
            case BookPart.Press when _frame == 0:
                Play(SoundNames.BookButton);
                break;
            case BookPart.Drop when _frame == 0:
                Play(SoundNames.BookFall);
                break;
            case BookPart.Drop when _frame == settings.BookFallFrames:
                Play(SoundNames.BookDrop);
                break;
            case BookPart.Open:
                PlayOpenFrame();
                break;
            case BookPart.Turn:
                PlayTurnFrame();
                break;
            case BookPart.Close:
                PlayCloseFrame();
                break;
            case BookPart.Eaten:
                PlayEatenFrame();
                break;
        }
    }

    private void PlayOpenFrame()
    {
        if (_frame == 0)
        {
            _openVersion = (_openVersion + 1) % settings.BookOpenRunUps.Count;
        }

        if (_frame == StartFrame(settings.BookOpenFrames - 2, settings.BookOpenRunUps[_openVersion]))
        {
            Play(SoundNames.BookOpen, version: _openVersion);
        }

        if (_frame == settings.BookOpenFrames + TagHitsOnCollarFrame)
        {
            Play(SoundNames.BookTag);
        }
    }

    private void PlayTurnFrame()
    {
        int turns = _spreads.Count - 1;
        if (_frame % settings.BookTurnStaggerFrames == 0 && _frame / settings.BookTurnStaggerFrames < turns)
        {
            Play(SoundNames.BookPage, turns > 1 ? PageLoudnessInAJump : 1);
        }
    }

    private void PlayCloseFrame()
    {
        if (_frame == 0)
        {
            _closeVersion = (_closeVersion + 1) % settings.BookCloseRunUps.Count;
            Play(SoundNames.BookTag, TagLoudnessOnClose);
        }

        if (_frame == StartFrame(settings.BookCollarGoesFrames + settings.BookCloseFrames - 1, settings.BookCloseRunUps[_closeVersion]))
        {
            Play(SoundNames.BookClose, version: _closeVersion);
        }
    }

    private void PlayEatenFrame()
    {
        _scraps.Step();
        if (BiteAt(_frame) is { Frame: 1 } bite)
        {
            (int x, int y) = BookLayout.Bites[bite.Number - 1];
            _scraps.TearOff(BookLayout.ClosedLeft + x, BookLayout.BookTop + y);
            Play(SoundNames.BookBite, version: bite.Number - 1);
        }
    }

    private BookBite? BiteAt(int frame)
    {
        int left = frame - settings.BookHoldFrames;
        if (left < 0)
        {
            return null;
        }

        int number = 1;
        foreach (int length in settings.BookBiteFrames.TakeWhile(length => left >= length))
        {
            left -= length;
            number++;
        }

        return new BookBite(number, left);
    }

    private int StartFrame(int momentFrame, TimeSpan runUp)
    {
        return Math.Max(0, (int)Math.Round(momentFrame - (runUp / settings.TickInterval)));
    }

    private void Play(string sound, double loudness = 1, int? version = null)
    {
        Sounded?.Invoke(new BookSound(sound, loudness, version));
    }
}
