namespace Apg.Cli;

/// <summary>Коды возврата процесса (см. §3 спецификации).</summary>
public static class ExitCodes
{
    public const int Ok = 0;
    public const int Failure = 1;
    public const int Usage = 2;
    public const int Interrupted = 130;
}
