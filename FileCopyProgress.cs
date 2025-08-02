namespace de.intronik.backup;

public record FileCopyProgress(string Source, string Destination, long BytesCopied, long BytesTotal)
{
    public double Percent => (double)BytesCopied / (double)BytesTotal;
    public override string ToString() => $"Copy \"{Source}\" ({Percent:0.0%})";
}
