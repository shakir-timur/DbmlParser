using Data.Entities.EfCore;
using DbmlParser;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SampleProject
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // example of DbmlTableMemberParser
            var dbmlFile = new FileInfo("./../../../SampleDB.dbml");
            var dbmlXdoc = XDocument.Load(dbmlFile.FullName);
            var parser = new DbmlTableMemberParser();
            var database = parser.ParseDbmlDatabase(dbmlXdoc.NamedDescendant("Database"));

            // generated db context test
            var connectionString = Properties.Settings.Default.AdventureWorks2014ConnectionString;
            var builder = new DbContextOptionsBuilder<EfCoreContext>();
            builder.UseSqlServer(connectionString);

            using (var context = new EfCoreContext(builder.Options))
            {
                var persons = context.Persons.ToList();
            }
        }
    }
}
