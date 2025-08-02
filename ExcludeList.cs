using System.Text.RegularExpressions;

namespace de.intronik.backup;

public class ExcludeList
{
    /*
     * *\tmp\    ; exclude all tmp directories
     * *.exe     ; exclude all executables
     * *tmp/*.
     */
    Regex[] excludeList;
    public ExcludeList()
    {
        excludeList = new Regex[0];
    }
    public ExcludeList(string list)
    {
        var lines = list.StartsWith("@") ? File.ReadAllLines(list.Substring(1)) : list.Trim('\"').Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
        excludeList = lines
            // trim comments
            .Select(line => { var i = line.IndexOf(';'); return (i < 0 ? line : line.Substring(0, i)).Trim(' ', '\t', '\n', '\a', '\r'); })
            // remove empty lines
            .Where(line => !String.IsNullOrEmpty(line))
            // transform wildcards in regulair expression pattern
            .Select(wildcard => "^" + Regex.Escape(wildcard.Replace("/", "\\")).Replace("\\*", ".*").Replace("\\?", ".") + "$")
            // compile pattern into regulair expresion
            .Select(pattern => new Regex(pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.IgnoreCase))
            // save as array, so the expression is evaluated
            .ToArray();
    }
    public bool Exclude(string path)
    {
        return excludeList.Any(re => re.IsMatch(path));
    }
}
