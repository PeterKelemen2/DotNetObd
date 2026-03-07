namespace DotNetObd.Elm327;

public static class Elm327Parser
{
    public static Elm327Response Parse(string command, string raw)
    {
        var response = new Elm327Response();

        var lines = raw
            .Split('\r', '\n')
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Where(l => l != command)
            .ToList();

        foreach (var line in lines)
        {
            if (line == "NO DATA")
            {
                return new Elm327Response { IsNoData = true };
            }

            if (line == "?")
            {
                return new Elm327Response
                {
                    IsError = true,
                    ErrorMessage = "Unknown command"
                };
            }

            if (line == "STOPPED")
            {
                return new Elm327Response
                {
                    IsError = true,
                    ErrorMessage = "Command stopped"
                };
            }

            response.DataLines.Add(line);
        }

        return response;
    }
}