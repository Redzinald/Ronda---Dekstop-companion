namespace App.Services;

public readonly record struct SheetStrip(int Index, double FromX, double ToX, double Closeness, double Lift, double Angle);
