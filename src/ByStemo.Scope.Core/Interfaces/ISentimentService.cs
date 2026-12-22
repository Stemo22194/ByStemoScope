using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Core.Interfaces;

public interface ISentimentService
{
    double Analyze(string text);
    string GetColor(double score);
}