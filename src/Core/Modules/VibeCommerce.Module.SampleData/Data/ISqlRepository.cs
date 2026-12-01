using System.Collections.Generic;

namespace VibeCommerce.Module.SampleData.Data
{
    public interface ISqlRepository
    {
        void RunCommand(string command);

        void RunCommands(IEnumerable<string> command);

        IEnumerable<string> PostgresCommands(IEnumerable<string> lines);
    }
}
