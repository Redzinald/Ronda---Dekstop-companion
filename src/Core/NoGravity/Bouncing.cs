using Core.Chance;
using Core.Settings;
using Core.Sound;

namespace Core.NoGravity;

public class Bouncing(FloatingBody body, FloatClipCatalog clips, FloatEffects effects, RondaSettings settings, Random random)
{
    private const double ReachesEarlier = 0.02;
    private const double PawsReachFurther = 14;
    private const double PawsTurnToWall = 14;
    private const double PawsTurnOnWall = 30;
    private const double KeepsAlongWall = 0.9;
    private const double PawsKeepSpin = 0.3;
    private const double PawsSpinVaries = 0.9;
    private const double PawsMaxSpin = 3;
    private const double FoldsAtLeast = 200;
    private const double SpinsOnWall = 0.4;
    private const double SlidesOnWall = 0.5;
    private const double LeastHitSpeed = 0.5;
    private const double Grip = 0.3;
    private const double LeastLeaveSpeed = 0.35;
    private const double GlanceOff = 1.85;
    private const double GlanceHeardFrom = 40;
    private const double HardPushFrom = 220;
    private const double NoseHurtsFrom = 90;
    private const double BodyHurtsFrom = 330;
    private const double YipChance = 0.5;

    public double StartsBefore(BodyPart part, double speed)
    {
        FloatClip clip = clips.Of(FloatClipNames.BounceOff(part));
        return (clip.TouchFrame / clip.Fps) + ReachesEarlier + (part == BodyPart.Paws ? PawsReachFurther / speed : 0);
    }

    public WallBounce Start(BodyPart part, WallAhead ahead)
    {
        double turn = Angles.Wrap(ahead.Wall.AngleWithPawsOnIt - body.Angle);
        WallBounce bounce = new(part, ahead.Wall, body.Angle + turn);
        if (ahead.In <= 0)
        {
            Hit(bounce);
        }

        return bounce;
    }

    public bool Step(WallBounce bounce, double seconds, Action<double> drift)
    {
        FloatClip clip = clips.Of(bounce.Clip);
        bounce.Frames += seconds * clip.Fps;
        if (!bounce.HasHit)
        {
            int reaching = Math.Min((int)bounce.Frames, clip.TouchFrame - 1);
            body.Move(seconds);
            Turn(bounce, seconds, PawsTurnToWall, body.Spin);
            if (body.GapTo(bounce.Wall, body.EdgesIn(bounce.Clip, reaching)) > 0)
            {
                body.Show(bounce.Clip, reaching);
                return true;
            }

            Hit(bounce);
        }

        int frame = (int)bounce.Frames;
        if (frame >= clip.Frames)
        {
            return false;
        }

        if (frame < clip.LeaveFrame)
        {
            StayOnTheWall(bounce, frame, seconds);
        }
        else
        {
            Leave(bounce, frame, seconds, drift);
        }

        return true;
    }

    private void Turn(WallBounce bounce, double seconds, double pawsTurn, double spin)
    {
        body.Angle += bounce.Part == BodyPart.Paws
            ? Angles.Wrap(bounce.TurnTo - body.Angle) * (1 - Math.Exp(-seconds * pawsTurn))
            : spin * seconds;
    }

    private void StayOnTheWall(WallBounce bounce, int frame, double seconds)
    {
        Turn(bounce, seconds, PawsTurnOnWall, bounce.LeaveSpin * SpinsOnWall);
        body.X += bounce.LeaveSpeedX * bounce.Slide * seconds * Math.Abs(bounce.Wall.Y);
        body.Y += bounce.LeaveSpeedY * bounce.Slide * seconds * Math.Abs(bounce.Wall.X);
        BodyEdges edges = body.EdgesIn(bounce.Clip, frame);
        body.KeepInside(edges);
        body.PressAgainst(bounce.Wall, edges, Math.Max(bounce.HitSpeed, FoldsAtLeast) * seconds);
        body.Show(bounce.Clip, frame);
    }

    private void Leave(WallBounce bounce, int frame, double seconds, Action<double> drift)
    {
        if (!bounce.HasLeft)
        {
            bounce.HasLeft = true;
            body.SpeedX = bounce.LeaveSpeedX;
            body.SpeedY = bounce.LeaveSpeedY;
            body.Spin = bounce.LeaveSpin;
            if (bounce.Part == BodyPart.Paws && bounce.HitSpeed > HardPushFrom)
            {
                effects.Play(SoundNames.Whoosh, 0.35);
            }
        }

        drift(seconds);
        BodyEdges edges = body.EdgesIn(bounce.Clip, frame);
        if (body.NextWall(edges) is { In: <= 0 } corner)
        {
            GlanceOffCorner(corner.Wall, edges);
        }

        body.Show(bounce.Clip, frame);
    }

    private void GlanceOffCorner(Wall wall, BodyEdges edges)
    {
        double speed = wall.SpeedInto(body.SpeedX, body.SpeedY);
        body.SpeedX -= GlanceOff * speed * wall.X;
        body.SpeedY -= GlanceOff * speed * wall.Y;
        if (speed > GlanceHeardFrom)
        {
            effects.Play(SoundNames.Land, Math.Clamp(speed / 600, 0.1, 0.8), 1.1);
            effects.Puff(body, wall, edges, speed);
        }
    }

    private void Hit(WallBounce bounce)
    {
        FloatClip clip = clips.Of(bounce.Clip);
        BodyEdges edges = body.EdgesIn(bounce.Clip, clip.TouchFrame);
        bounce.HasHit = true;
        bounce.Frames = clip.TouchFrame;
        bounce.HitSpeed = bounce.Wall.SpeedInto(body.SpeedX, body.SpeedY);
        body.KeepInside(edges);
        if (bounce.Part == BodyPart.Paws)
        {
            PushOff(bounce);
        }
        else
        {
            Rebound(bounce, edges);
        }

        effects.Puff(body, bounce.Wall, edges, bounce.HitSpeed);
        PlayHit(bounce);
    }

    private void PushOff(WallBounce bounce)
    {
        Wall wall = bounce.Wall;
        double speed = bounce.HitSpeed;
        double away = Math.Max(speed * settings.NoGravityPawsKeep, speed > settings.NoGravitySoftHit ? settings.NoGravityPushOff : 0);
        bounce.LeaveSpeedX = ((body.SpeedX - (speed * wall.X)) * KeepsAlongWall) - (wall.X * away);
        bounce.LeaveSpeedY = ((body.SpeedY - (speed * wall.Y)) * KeepsAlongWall) - (wall.Y * away);
        bounce.LeaveSpin = Math.Clamp((body.Spin * PawsKeepSpin) + random.Between(-PawsSpinVaries, PawsSpinVaries), -PawsMaxSpin, PawsMaxSpin);
    }

    private void Rebound(WallBounce bounce, BodyEdges edges)
    {
        Wall wall = bounce.Wall;
        (double alongX, double alongY) = (-wall.Y, wall.X);
        (double touchX, double touchY) = edges.TouchPointOn(wall);
        double inertia = settings.NoGravityInertia;
        double pointSpeedX = body.SpeedX - (body.Spin * touchY);
        double pointSpeedY = body.SpeedY + (body.Spin * touchX);

        double armInto = (touchX * wall.Y) - (touchY * wall.X);
        double into = Math.Max(wall.SpeedInto(pointSpeedX, pointSpeedY), bounce.HitSpeed * LeastHitSpeed);
        double push = -(1 + KeepOf(bounce.Part)) * into / (1 + (armInto * armInto / inertia));

        double armAlong = (touchX * alongY) - (touchY * alongX);
        double along = (pointSpeedX * alongX) + (pointSpeedY * alongY);
        double mostRub = Math.Abs(push) * Grip;
        double rub = Math.Clamp(-along / (1 + (armAlong * armAlong / inertia)), -mostRub, mostRub);

        double speedX = body.SpeedX + (push * wall.X) + (rub * alongX);
        double speedY = body.SpeedY + (push * wall.Y) + (rub * alongY);
        double missing = Math.Max(0, (bounce.HitSpeed * LeastLeaveSpeed) + wall.SpeedInto(speedX, speedY));
        bounce.LeaveSpeedX = speedX - (missing * wall.X);
        bounce.LeaveSpeedY = speedY - (missing * wall.Y);
        bounce.LeaveSpin = Math.Clamp(body.Spin + (((armInto * push) + (armAlong * rub)) / inertia), -settings.NoGravityMaxSpin, settings.NoGravityMaxSpin);
        bounce.Slide = SlidesOnWall;
    }

    private double KeepOf(BodyPart part)
    {
        return part switch
        {
            BodyPart.Back => settings.NoGravityBackKeep,
            BodyPart.Nose => settings.NoGravityNoseKeep,
            _ => settings.NoGravityBumKeep,
        };
    }

    private void PlayHit(WallBounce bounce)
    {
        double speed = bounce.HitSpeed;
        double loudness = Math.Clamp(speed / 500, 0.12, 1);
        effects.Play(SoundNames.Land, loudness, bounce.Part == BodyPart.Paws ? 1.1 : 0.85);
        if (bounce.Part == BodyPart.Nose && speed > NoseHurtsFrom)
        {
            effects.Play(SoundNames.Clunk, 0.3 + (0.4 * loudness), 1.2);
            effects.Play(SoundNames.Yip, 0.3 + (0.35 * loudness));
        }
        else if (bounce.Part is BodyPart.Back or BodyPart.Bum && speed > BodyHurtsFrom && random.NextDouble() < YipChance)
        {
            effects.Play(SoundNames.Yip, 0.3 + (0.4 * loudness));
        }
    }
}
