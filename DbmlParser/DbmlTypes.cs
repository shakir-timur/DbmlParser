using System.Collections.Generic;
using System.Text;

namespace DbmlParser
{
    public class DbmlDatabse
    {
        public ISet<Table> Tables { get; set; }
        public ISet<TableFunction> TableFunctions { get; set; }
        public ISet<ScalarFunction> ScalarFunctions { get; set; }
        public ISet<StoredProcedure> StoredProcedures { get; set; }
        public List<FluentRequiredType> FluentRequiredTypes { get; set; } = new List<FluentRequiredType>();
        public Dictionary<string, Table> TypeTableSet { get; set; }
    }

    public class Table
    {
        public DbmlDatabse DataBase { get; }

        public Table(DbmlDatabse databse)
        {
            DataBase = databse;
        }

        public string TypeName { get; set; }
        public string Member { get; set; }
        public string Name { get; set; }
        public List<Column> Columns { get; } = new List<Column>();
        public List<Association> Associations { get; } = new List<Association>();

        public TableAttributes Attributes { get; set; } = new TableAttributes();

        public override bool Equals(object obj)
        {
            return obj is Table otherTable && Name.Equals(otherTable.Name) && Member.Equals(otherTable.Member);
        }

        public override int GetHashCode()
        {
            return (Name, Member).GetHashCode();
        }

        public override string ToString() => $"{Name}";

        internal string DebugString
        {
            get
            {
                var sb = new StringBuilder();
                sb.AppendLine(this.ToString());

                sb.AppendLine("Columns:");

                foreach (var c in Columns)
                {
                    sb.AppendLine($"{'\t'}{c}");
                }

                sb.AppendLine("Rels:");

                foreach (var a in Associations)
                {
                    sb.AppendLine($"{'\t'}{a}");
                }

                return sb.ToString();
            }
        }
    }

    public class ProcedureBase
    {
        public string Name { get; set; }
        public string Method { get; set; }
        public IEnumerable<Parameter> Parameters { get; set; }

        public override bool Equals(object obj)
        {
            var proc = obj as ProcedureBase;
            return proc != null && Name.Equals(proc.Name);
        }

        public override int GetHashCode()
        {
            return Name.GetHashCode();
        }
    }

    // IsComposable - true if a function; false if a stored procedure.
    public class TableFunction : ProcedureBase
    {
        public ElementType ElementType { get; set; }
    }

    public class ScalarFunction : ProcedureBase
    {
        public Return Return { get; set; }
    }

    public class StoredProcedure : ProcedureBase
    {
        public Return Return { get; set; }
        public ElementType ElementType { get; set; }
    }

    public abstract class TypedEntry
    {
        /// <summary> DB column or param name </summary>
        public string Name { get; set; }
        public string Type { get; set; }
        public string DbType { get; set; }

    }

    public class ColumnBase : TypedEntry
    {
        public string CanBeNull { get; set; }
    }

    public class Column : ColumnBase
    {
        private string _member;

        public Column(Table table)
        {
            Table = table;
        }

        public Table Table { get; }

        /// <summary> prop name </summary>
        public string Member { get { return _member ?? Name; } set { _member = value; } }
        public string IsDbGenerated { get; set; }
        public string IsPrimaryKey { get; set; }

        public ColumnAttributes Attributes { get; set; } = new ColumnAttributes();

        public override string ToString()
        {
            return $"{Name} {DbType}, {Member} {Type}";
        }

        public override bool Equals(object obj)
        {
            var otherCol = obj as Column;
            if (otherCol is null) { return false; }

            return this.Name == otherCol.Name && this.Type == otherCol.Type && this.Member == otherCol.Member;
        }

        public override int GetHashCode()
        {
            return Name.GetHashCode() + 7 * Type.GetHashCode() + 7 * Member.GetHashCode();
        }
    }

    public class Parameter : TypedEntry
    {
    }

    public class Return : TypedEntry
    {
    }

    public class ElementType
    {
        public string Name { get; set; }
        public List<ColumnBase> Columns { get; } = new List<ColumnBase>();
    }

    public class Association
    {
        public Association(Table table)
        {
            Table = table;
        }

        public Table Table { get; }
        public string Name { get; set; }
        public string Member { get; set; }
        public string ThisKey { get; set; }
        public string OtherKey { get; set; }
        public string TypeName { get; set; }
        public bool IsForeignKey { get; set; }
        public string DeleteRule { get; set; }
        public bool DeleteOnNull { get; set; }
        public Cardinality? Cardinality { get; set; }
        public override string ToString() => $"{Name} {Table.Name} {ThisKey} - {OtherKey}";

        // association are supposed to be declared twice (once per table), one declaration is enough
        internal bool IsRelationDeclared { get; set; }
    }

    public class TableAttributes
    {
        public TableKeyType TableKeyType { get; set; }
        public bool IsOneKey => TableKeyType == TableKeyType.OneKey;
    }

    public class ColumnAttributes
    {
        public bool IsPrimaryKey { get; set; }
        public bool IsForeignKey { get; set; }
        public bool IsIdentity { get; set; }
        public bool IsDbGenerated { get; set; }
        public bool IsRequired { get; set; }
        public List<Association> Associations { get; } = new List<Association>();
    }

    public class FluentRequiredType
    {
        public Table Table { get; set; }

        public List<FluentRequirement> FluentRequrements { get; } = new List<FluentRequirement>();
    }
}
