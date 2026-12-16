using BlazorApp.Entities;
namespace BlazorApp.Data;

public class HelperFunctions()
{

    public static Dictionary<int, object> ConvertBracket(List<RegionalMatchupGroup> regionalMatchupGroups)
    {
        try
        {
            var matchups = regionalMatchupGroups;
            var bracket = new Dictionary<int, object>();

            foreach (var region in matchups)
            {
                var regionDict = new Dictionary<string, object>
                {
                    ["RegionalClass"] = region.RegionalMatchupDetails.RegionalClass
                };

                var matchupsDict = new Dictionary<int, object>();

                foreach (var mg in region.RegionalMatchupDetails.RegionalMatchups)
                {
                    var matchupDict = new Dictionary<string, object>
                    {
                        [key: "MatchupClass"] = mg.Matchup.MatchupClass,
                        [key: "NextMatchup"] = mg.Matchup.NextMatchup,
                        [key: "NextMatchupTeam"] = mg.Matchup.NextMatchupTeam,
                        [key: "Regional"] = mg.Matchup.Regional,
                        [key: "Round"] = mg.Matchup.Round
                    };

                    if (mg.Matchup.Team1 != null)
                    {
                        var team1Dict = new Dictionary<string, object>
                        {
                            [key: "Name"] = mg.Matchup.Team1.Name,
                            [key: "Seed"] = mg.Matchup.Team1.Seed
                        };
                        matchupDict[key: "Team1"] = team1Dict;
                    }
                    if (mg.Matchup.Team2 != null)
                    {
                        var team2Dict = new Dictionary<string, object>
                        {
                            [key: "Name"] = mg.Matchup.Team2.Name,
                            [key: "Seed"] = mg.Matchup.Team2.Seed
                        };
                        matchupDict[key: "Team2"] = team2Dict;
                    }
                    matchupsDict[mg.Id] = matchupDict;
                }

                regionDict["RegionalMatchups"] = matchupsDict;

                bracket[region.Id] = regionDict;
            }
            return bracket;
        }
        catch (Exception e)
        {
            Console.Write(e);
        }
        return [];
    }

    public static Dictionary<string, object> ConvertStats(List<StatDetails> statDetails)
    {
        var stats = new Dictionary<string, object>();

        foreach(var details in statDetails)
        {
            var statProbDict = new Dictionary<int, object>();

            foreach(var stat in details.Stats)
            {
                var probDict = new Dictionary<string, object>
                {
                    [key: "Probability"] = stat.Probability
                };
                statProbDict[stat.Id] = probDict;
            }

            stats[details.Id] = statProbDict;
        }
        return stats;
    }

    public static string GetFriendlyFirebaseAuthError(Exception ex)
    {
        var msg = ex.Message.ToUpperInvariant();
        Console.Write(msg);

        // LOGIN + REGISTER shared errors
        if (msg.Contains("INVALID-LOGIN-CREDENTIALS") ||
            msg.Contains("INVALID-PASSWORD"))
            return "The email or password you entered is incorrect.";

        if (msg.Contains("EMAIL-NOT-FOUND"))
            return "No account exists with that email address.";

        if (msg.Contains("USER-DISABLED"))
            return "This account has been disabled.";

        if (msg.Contains("TOO-MANY-ATTEMPTS"))
            return "Too many attempts. Please wait a moment and try again.";

        if (msg.Contains("MISSING-PASSWORD"))
            return "Please enter your password.";

        if (msg.Contains("MISSING-EMAIL"))
            return "Please enter your email address.";

        if (msg.Contains("INVALID-EMAIL"))
            return "Please enter a valid email address.";

        // REGISTER‑specific errors
        if (msg.Contains("EMAIL-EXISTS"))
            return "An account with this email already exists.";

        if (msg.Contains("WEAK-PASSWORD"))
            return "Your password is too weak. Try adding more characters or symbols.";

        if (msg.Contains("OPERATION-NOT-ALLOWED"))
            return "Email/password sign‑ups are disabled for this project.";

        // fallback
        return "Something went wrong. Please try again.";
    }

    public static (int,int) GetBracketPoints(TourneyGroup officialBracket, TourneyGroup bracket)
	{
		int correct = 0;
        int picks = 0;

		foreach (var region in bracket.RegionalMatchupGroups)
		{
			var officialRegion = officialBracket.RegionalMatchupGroups.FirstOrDefault(r => r.Id == region.Id);
			if (officialRegion == null) continue;

			foreach (var matchup in region.RegionalMatchupDetails.RegionalMatchups)
			{
				if(matchup.Matchup.Round == 1) continue;

				var officialMatchup = officialRegion.RegionalMatchupDetails.RegionalMatchups
					.FirstOrDefault(m => m.Id == matchup.Id);

				if (officialMatchup == null) continue;

				// Skip if official winner is missing
				var officialWinner1 = officialMatchup.Matchup.Team1.Name;
				if (string.IsNullOrWhiteSpace(officialWinner1))
					continue;

				// Determine user's winner
				var userWinner1 = matchup.Matchup.Team1.Name;

				if (!string.IsNullOrWhiteSpace(userWinner1) &&
					userWinner1.Equals(officialWinner1, StringComparison.OrdinalIgnoreCase))
				{
					correct+=100*(matchup.Matchup.Round - 1);
                    picks++;
				}

				// Skip if official winner is missing
				var officialWinner2 = officialMatchup.Matchup.Team2.Name;
				if (string.IsNullOrWhiteSpace(officialWinner2))
					continue;

				// Determine user's winner
				var userWinner2 = matchup.Matchup.Team2.Name;

				if (!string.IsNullOrWhiteSpace(userWinner2) &&
					userWinner2.Equals(officialWinner2, StringComparison.OrdinalIgnoreCase))
				{
					correct+=100*(matchup.Matchup.Round - 1);
                    picks++;
				}
			}
		}
        if(!string.IsNullOrWhiteSpace(bracket.Champion) && bracket.Champion.Equals(officialBracket.Champion, StringComparison.OrdinalIgnoreCase)){
            correct+=1000;
            picks++;
        }

		return (correct, picks);
	}

    public static (int,int) GetPossiblePoints(TourneyGroup officialBracket)
    {
        int total = 0;
        int picks = 0;

        foreach (var region in officialBracket.RegionalMatchupGroups)
        {
            foreach (var matchup in region.RegionalMatchupDetails.RegionalMatchups)
            {
                // Skip Round 1 (no points awarded)
                if (matchup.Matchup.Round == 1)
                    continue;

                // Official winners determine whether points are still possible
                var officialWinner1 = matchup.Matchup.Team1.Name;
                var officialWinner2 = matchup.Matchup.Team2.Name;

                // If neither team has a winner populated, this matchup is still undecided → no possible points yet
                if (string.IsNullOrWhiteSpace(officialWinner1) &&
                    string.IsNullOrWhiteSpace(officialWinner2))
                {
                    continue;
                }

                // Each matchup has 2 possible picks (Team1 and Team2)
                int roundPoints = 100 * (matchup.Matchup.Round - 1);

                // Count possible points only for teams that have official winners populated
                if (!string.IsNullOrWhiteSpace(officialWinner1)){
                    total += roundPoints;
                    picks++;
                }

                if (!string.IsNullOrWhiteSpace(officialWinner2)){
                    total += roundPoints;
                    picks++;
                }
            }
        }

        // Champion: only count if champion is known
        if (!string.IsNullOrWhiteSpace(officialBracket.Champion))
        {
            total += 1000;
            picks++;
        }

        return (total, picks);
    }

    public static void SyncTeamNamesAcrossBrackets(List<TourneyGroup> userBrackets, TourneyGroup officialBracket)
    {
        if (userBrackets == null || officialBracket == null)
            return;

        // 1. Extract all official team names
        var officialNames = officialBracket.RegionalMatchupGroups
            .SelectMany(r => r.RegionalMatchupDetails.RegionalMatchups)
            .SelectMany(m => new[] { m.Matchup.Team1.Name, m.Matchup.Team2.Name })
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 2. Build a global name map (old → new)
        var nameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var bracket in userBrackets)
        {
            var userNames = bracket.RegionalMatchupGroups
                .SelectMany(r => r.RegionalMatchupDetails.RegionalMatchups)
                .SelectMany(m => new[] { m.Matchup.Team1.Name, m.Matchup.Team2.Name })
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var userName in userNames)
            {
                if (string.IsNullOrWhiteSpace(userName) || nameMap.ContainsKey(userName))
                    continue;

                // 1. Exact match → skip
                if (officialNames.Contains(userName, StringComparer.OrdinalIgnoreCase))
                    continue;

                // 2. Play-in match: "Arizona St/Nevada" → "Nevada"
                var parts = userName.Split('/', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    var trimmed = part.Trim();
                    if (officialNames.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                    {
                        nameMap[userName] = trimmed;
                        break;
                    }
                }

                if (nameMap.ContainsKey(userName))
                    continue;

                // 3. Fuzzy match for misspellings
                var bestMatch = officialNames
                    .Select(o => new { Name = o, Distance = LevenshteinDistance(userName, o) })
                    .OrderBy(x => x.Distance)
                    .FirstOrDefault();

                if (bestMatch != null && bestMatch.Distance <= 3 && !string.IsNullOrWhiteSpace(bestMatch.Name))
                {
                    nameMap[userName] = bestMatch.Name;
                }
            }
        }

        // 3. Apply updates to every bracket
        foreach (var bracket in userBrackets)
        {
            foreach (var group in bracket.RegionalMatchupGroups)
            {
                foreach (var matchup in group.RegionalMatchupDetails.RegionalMatchups)
                {
                    if (!string.IsNullOrWhiteSpace(matchup.Matchup.Team1.Name) && nameMap.TryGetValue(matchup.Matchup.Team1.Name, out var newName1))
                        matchup.Matchup.Team1.Name = newName1;

                    if (!string.IsNullOrWhiteSpace(matchup.Matchup.Team2.Name) && nameMap.TryGetValue(matchup.Matchup.Team2.Name, out var newName2))
                        matchup.Matchup.Team2.Name = newName2;
                }
            }

            // 4. Update Champion if needed
            if (!string.IsNullOrWhiteSpace(bracket.Champion) &&
                nameMap.TryGetValue(bracket.Champion, out var newChampion))
            {
                bracket.Champion = newChampion;
            }
        }
    }

    // Basic Levenshtein distance for fuzzy matching
    private static int LevenshteinDistance(string a, string b)
    {
        if (string.IsNullOrEmpty(a)) return b.Length;
        if (string.IsNullOrEmpty(b)) return a.Length;

        var d = new int[a.Length + 1, b.Length + 1];

        for (int i = 0; i <= a.Length; i++)
            d[i, 0] = i;

        for (int j = 0; j <= b.Length; j++)
            d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;

                d[i, j] = Math.Min(
                    Math.Min(
                        d[i - 1, j] + 1,      // deletion
                        d[i, j - 1] + 1),     // insertion
                    d[i - 1, j - 1] + cost); // substitution
            }
        }

        return d[a.Length, b.Length];
    }
}