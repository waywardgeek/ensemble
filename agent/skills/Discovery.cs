namespace Ensemble;

public sealed partial class Skills
{
    private partial Dictionary<string, SkillDefinition> ReadCatalog(Agent owner)
    {
        var candidate = new Dictionary<string, SkillDefinition>(StringComparer.Ordinal);
        // A draft manual is not a reason to stop unrelated work. Keep the strict
        // parser, but isolate individual file failures at the catalog boundary.
        // Required activation closures still validate before granting anything.
        foreach (string path in Directory.GetFiles(sourceDirectory, "SKILL.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            SkillDefinition definition;
            try
            {
                definition = Parse(File.ReadAllText(path), path);
            }
            catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                owner.Parent().Log($"skills: skipped unreadable or invalid manual {path}: {error.Message}");
                continue;
            }
            if (!candidate.TryAdd(definition.Name, definition))
            {
                throw new InvalidDataException("Duplicate skill: " + definition.Name);
            }
        }
        return candidate;
    }

    // Called at actor admission boundaries, never by historical request rendering.
    // The configured directory is host-selected executable configuration, not a
    // workspace search path. Discovery itself grants no tools or MCP connections.
    private partial void RefreshCatalog()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(destroyed, this);
            if (Parent().Configuration().SandboxRoot.Length != 0) return;

            var candidate = ReadCatalog(Parent());
            // Active packages keep their templates and grants stable. Pending
            // manuals retain their recorded text, but a new activation must use
            // the current discovered package rather than the revoked template.
            foreach (var skill in Active().Where(skill => !skill.Pending))
            {
                if (definitions.TryGetValue(skill.Name, out var activeDefinition))
                {
                    candidate[skill.Name] = activeDefinition;
                }
            }
            // Publish only after every file has parsed and collisions have been
            // checked. Readers never observe a dictionary being cleared/refilled.
            definitions = candidate;
        }
    }

    internal partial string DiscoveryInstruction()
    {
        RefreshCatalog();
        lock (gate)
        {
            var names = LoadableSkills();
            return "Current skills available through load_skill (this current list supersedes skill lists in retained manuals; discovery grants nothing):\n"
                + (names.Length == 0 ? "None." : string.Join("\n", names.Select(name =>
                    $"- {name}: {definitions[name].Description}")));
        }
    }
}
