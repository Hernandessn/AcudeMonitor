using System.Globalization;
using System.Text;

namespace AcudeMonitor.Application.Common.Pagination;

public static class MeasurementCursorCodec
{
    private const string Version = "v1";
    private const char Separator = '|';
    public const int MaxLength = 200;

    private static readonly UTF8Encoding StrictUtf8 =
        new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static string Encode(DateTimeOffset measuredAt, Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "O identificador da medição não pode ser vazio.",
                nameof(id));
        }

        var payload = string.Join(
            Separator,
            Version,
            measuredAt.ToString("O", CultureInfo.InvariantCulture),
            id.ToString("D"));

        var bytes = Encoding.UTF8.GetBytes(payload);

        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static MeasurementCursor Decode(string cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            throw new FormatException("O cursor informado é inválido.");
        }

        if (cursor.Length > MaxLength)
        {
            throw new FormatException("O cursor informado excede o tamanho máximo permitido.");
        }

        try
        {
            var bytes = DecodeBase64Url(cursor);
            var payload = StrictUtf8.GetString(bytes);

            var parts = payload.Split(Separator);

            if (parts.Length != 3 || parts[0] != Version)
            {
                throw new FormatException("O formato ou a versão do cursor é inválido.");
            }

            if (!DateTimeOffset.TryParseExact(
                    parts[1],
                    "O",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var measuredAt))
            {
                throw new FormatException("A data do cursor é inválida.");
            }

            if (!Guid.TryParseExact(parts[2], "D", out var id) ||
                id == Guid.Empty)
            {
                throw new FormatException("O identificador do cursor é inválido.");
            }

            return new MeasurementCursor(measuredAt, id);
        }
        catch (FormatException)
        {
            throw;
        }
        catch (ArgumentException)
        {
            throw new FormatException("O cursor informado é inválido.");
        }
    }

    private static byte[] DecodeBase64Url(string cursor)
    {
        if (cursor.Length % 4 == 1 ||
            cursor.Any(character =>
                !char.IsAsciiLetterOrDigit(character) &&
                character != '-' &&
                character != '_'))
        {
            throw new FormatException("O cursor não possui uma codificação válida.");
        }

        var base64 = cursor
            .Replace('-', '+')
            .Replace('_', '/');

        base64 += new string('=', (4 - base64.Length % 4) % 4);

        return Convert.FromBase64String(base64);
    }
}