using System.Linq;

namespace DbmlParser
{
    public class SchemaHelper
    {
        public void AssignRelationAttributes(DbmlDatabse databse)
        {
            foreach (var table in databse.Tables)
            {
                foreach (var assocation in table.Associations)
                {
                    var thisKeys = assocation.ThisKey.Split(',');

                    foreach (var key in thisKeys)
                    {
                        var column = table.Columns.Single(c => c.Member == key);

                        column.Attributes.Associations.Add(assocation);

                        if (assocation.IsForeignKey)
                        {
                            column.Attributes.IsForeignKey = true;
                        }
                    }
                }
            }
        }

        public void FillFluentRequredList(DbmlDatabse dataBase)
        {
            foreach (var table in dataBase.Tables)
            {
                if (table.Attributes.TableKeyType == TableKeyType.CompositeKey)
                {
                    AddFluentRequirement(dataBase, table, FluentRequirement.CompositeKey);
                }

                if (table.Attributes.TableKeyType == TableKeyType.KeyLess)
                {
                    AddFluentRequirement(dataBase, table, FluentRequirement.HasNoKey);
                }

                foreach (var column in table.Columns)
                {
                    if (column.Type.EndsWith(".Binary") || column.Type.EndsWith(".XElement"))
                    {
                        AddFluentRequirement(dataBase, table, FluentRequirement.TypeConverter);
                    }
                }

                if (table.Associations.Count > 0)
                {
                    AddFluentRequirement(dataBase, table, FluentRequirement.ForeignKey);
                }
            }
        }

        private void AddFluentRequirement(DbmlDatabse dataBase, Table table, FluentRequirement fluentRequirement)
        {
            var frt = dataBase.FluentRequiredTypes.SingleOrDefault(f => f.Table == table);

            if (frt is null)
            {
                frt = new FluentRequiredType { Table = table };
                dataBase.FluentRequiredTypes.Add(frt);
            }

            if (!frt.FluentRequrements.Any(f => f == fluentRequirement))
            {
                frt.FluentRequrements.Add(fluentRequirement);
            }
        }
    }
}
