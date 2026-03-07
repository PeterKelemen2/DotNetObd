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
            // .Where(l => l != command)
            .Where(l => !l.StartsWith(command))
            .ToList();

        bool sawQuestionMark = false;

        foreach (var line in lines)
        {
            if (line == "NO DATA")
            {
                return new Elm327Response { IsNoData = true };
            }

            if (line == "?")
            {
                sawQuestionMark = true;
                continue;
            }

            if (line == "STOPPED")
            {
                return new Elm327Response
                {
                    IsError = true,
                    ErrorMessage = "Command stopped"
                };
            }

            if (line.StartsWith("SEARCHING"))
                continue;

            if (line == "NO DATA")
                return new Elm327Response { IsNoData = true };

            if (line.Contains("UNABLE TO CONNECT"))
                return new Elm327Response { IsError = true, ErrorMessage = "Unable to connect" };

            response.DataLines.Add(line);
        }
        
        if (response.DataLines.Count == 0 && sawQuestionMark)
        {
            return new Elm327Response
            {
                IsError = true,
                ErrorMessage = "Unknown command"
            };
        }

        return response;
    }
}