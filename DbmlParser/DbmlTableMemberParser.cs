using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;

namespace DbmlParser
{
    public class DbmlTableMemberParser
    {
        private const string TYPE = "Type";
        private const string NAME = "Name";
        private const string TABLE = "Table";
        private const string FUNCTION = "Function";
        private const string COLUMN = "Column";
        private const string DBTYPE = "DbType";
        private const string CANBENULL = "CanBeNull";
        private const string IS_PRIMARY_KEY = "IsPrimaryKey";
        private const string IS_DB_GENERATED = "IsDbGenerated";
        private const string DATABASE = "Database";
        private const string ASSOCIATION = "Association";
        private const string MEMBER = "Member";
        private const string THIS_KEY = "ThisKey";
        private const string OTHER_KEY = "OtherKey";
        private const string IS_FOREIGN_KEY = "IsForeignKey";
        private const string DELETE_RULE = "DeleteRule";
        private const string DELETE_ON_NULL = "DeleteOnNull";
        private const string IS_COMPOSABLE = "IsComposable";
        private const string ELEMENT_TYPE = "ElementType";
        private const string RETURN = "Return";
        private const string METHOD = "Method";
        private const string PARAMETER = "Parameter";
        private const string CARDINALITY = "Cardinality";

        private readonly SchemaHelper _schemaHelper = new SchemaHelper();
        private DbmlDatabse _dataBase;

        public string[] GetXmlMembers(XElement element)
        {
            var typeElements = element.NamedDescendants(TABLE);

            var columns = typeElements.First().NamedDescendants(COLUMN);

            return columns
                .SelectMany(c => c.Attributes())
                .Select(a => a.Name.LocalName)
                .ToArray();
        }

        public Table ParseTableElement(XElement tableElement)
        {
            Trace.Assert(tableElement.Name.LocalName == TABLE);

            var table = new Table(_dataBase)
            {
                Name = tableElement.NamedAttribute(NAME),
                Member = tableElement.NamedAttribute(MEMBER),
                TypeName = tableElement.NamedDescendants(TYPE).Single().NamedAttribute(NAME)
            };

            var columns = ParseColumnsFromTableElement(table, tableElement);
            table.Columns.AddRange(columns);

            var associations = ParseAssociationsFromTableElement(table, tableElement);
            table.Associations.AddRange(associations);

            return table;
        }

        public IEnumerable<Column> ParseColumnsFromTableElement(Table table, XElement tableElem)
        {
            Trace.Assert(tableElem.Name.LocalName == TABLE);

            var columnElements = tableElem.NamedDescendants(COLUMN);
            var result = new List<Column>();

            foreach (var colElem in columnElements)
            {
                var column = ParseColumnElement(table, colElem);
                result.Add(column);
            }

            return result;
        }

        public IEnumerable<Association> ParseAssociationsFromTableElement(Table table, XElement tableElem)
        {
            Trace.Assert(tableElem.Name.LocalName == TABLE);

            var associations = tableElem.NamedDescendants(ASSOCIATION);
            var result = new List<Association>();

            foreach (var associationElem in associations)
            {
                var association = ParseAssociationElement(table, associationElem);
                result.Add(association);
            }

            return result;
        }

        public Column ParseColumnElement(Table table, XElement columnElement)
        {
            Trace.Assert(columnElement.Name.LocalName == COLUMN);

            string name = columnElement.NamedAttribute(NAME);
            string member = columnElement.NamedAttribute(MEMBER);
            string type = columnElement.NamedAttribute(TYPE);
            string dbType = columnElement.NamedAttribute(DBTYPE);
            string canBeNull = columnElement.NamedAttribute(CANBENULL);
            string isDbGenerated = columnElement.NamedAttribute(IS_DB_GENERATED);
            string isPrimaryKey = columnElement.NamedAttribute(IS_PRIMARY_KEY);

            return new Column(table)
            {
                Name = name,
                Member = member,
                Type = type,
                DbType = dbType,
                CanBeNull = canBeNull,
                IsDbGenerated = isDbGenerated,
                IsPrimaryKey = isPrimaryKey
            };
        }

        public Association ParseAssociationElement(Table table, XElement associationElem)
        {
            Trace.Assert(associationElem.Name.LocalName == ASSOCIATION);

            string name = associationElem.NamedAttribute(NAME);
            string member = associationElem.NamedAttribute(MEMBER);
            string thisKey = associationElem.NamedAttribute(THIS_KEY);
            string otherKey = associationElem.NamedAttribute(OTHER_KEY);
            string type = associationElem.NamedAttribute(TYPE);
            string isForeignKey = associationElem.NamedAttribute(IS_FOREIGN_KEY);
            string deleteRule = associationElem.NamedAttribute(DELETE_RULE);
            string deleteOnNull = associationElem.NamedAttribute(DELETE_ON_NULL);
            string cardinality = associationElem.NamedAttribute(CARDINALITY);

            return new Association(table)
            {
                Name = name,
                Member = member,
                ThisKey = thisKey,
                OtherKey = otherKey,
                TypeName = type,
                IsForeignKey = bool.TryParse(isForeignKey, out bool isFk) && isFk,
                DeleteRule = deleteRule,
                DeleteOnNull = bool.TryParse(deleteOnNull, out bool delOnNull) && delOnNull,
                Cardinality = Enum.TryParse<Cardinality>(cardinality, true, out var cardlty) ? cardlty : (Cardinality?)null,
            };
        }

        public ScalarFunction ParseScalarFunctionElement(XElement scalarFuncElement)
        {
            Trace.Assert(scalarFuncElement.Name.LocalName == FUNCTION);

            string name = scalarFuncElement.NamedAttribute(NAME);
            string method = scalarFuncElement.NamedAttribute(METHOD);

            IEnumerable<Parameter> parameters = GetElementParameters(scalarFuncElement);

            var returnElem = scalarFuncElement.NamedDescendants(RETURN).Single();
            Return funcReturn = new Return()
            {
                Type = returnElem.NamedAttribute(TYPE)
            };

            return new ScalarFunction()
            {
                Name = name,
                Method = method,
                Parameters = parameters,
                Return = funcReturn
            };
        }

        public TableFunction ParseTableFunctionElement(XElement tableFuncElement)
        {
            Trace.Assert(tableFuncElement.Name.LocalName == FUNCTION);

            string name = tableFuncElement.NamedAttribute(NAME);
            string method = tableFuncElement.NamedAttribute(METHOD);

            IEnumerable<Parameter> parameters = GetElementParameters(tableFuncElement);
            ElementType elementType = ParseElementType(tableFuncElement.NamedDescendants(ELEMENT_TYPE).Single());

            return new TableFunction()
            {
                Name = name,
                Method = method,
                Parameters = parameters,
                ElementType = elementType
            };
        }

        private ElementType ParseElementType(XElement elementType)
        {
            Trace.Assert(elementType.Name.LocalName == ELEMENT_TYPE);

            string name = elementType.NamedAttribute(NAME);
            var columns = ParseColumnsOfElementType(elementType);

            var result = new ElementType()
            {
                Name = name
            };

            result.Columns.AddRange(columns);
            return result;
        }

        private IEnumerable<ColumnBase> ParseColumnsOfElementType(XElement elementType)
        {
            Trace.Assert(elementType.Name.LocalName == ELEMENT_TYPE);

            var paramters = elementType.NamedDescendants(COLUMN);

            return paramters.Select(p => new ColumnBase()
            {
                Name = p.NamedAttribute(NAME),
                DbType = p.NamedAttribute(DBTYPE),
                Type = p.NamedAttribute(TYPE),
                CanBeNull = p.NamedAttribute(CANBENULL)
            });
        }

        private IEnumerable<Parameter> GetElementParameters(XElement element)
        {
            var paramElements = element.NamedDescendants(PARAMETER);

            return paramElements.Select(p => ParseParamElement(p));
        }

        private Parameter ParseParamElement(XElement param)
        {
            Trace.Assert(param.Name.LocalName == PARAMETER);

            string name = param.NamedAttribute(NAME);
            string dbType = param.NamedAttribute(DBTYPE);
            string type = param.NamedAttribute(TYPE);

            return new Parameter()
            {
                Name = name,
                DbType = dbType,
                Type = type
            };
        }

        private StoredProcedure ParseStoredProcedureElement(XElement spElement)
        {
            Trace.Assert(spElement.Name.LocalName == FUNCTION);

            string name = spElement.NamedAttribute(NAME);
            string method = spElement.NamedAttribute(METHOD);

            IEnumerable<Parameter> parameters = GetElementParameters(spElement);

            var elemTypeElement = spElement.NamedDescendants(ELEMENT_TYPE).SingleOrDefault();
            ElementType elementType = elemTypeElement != null ? ParseElementType(elemTypeElement) : null;

            var returnElem = spElement.NamedDescendants(RETURN).SingleOrDefault();

            Return funcReturn = returnElem != null
                ? new Return()
                {
                    Type = returnElem.NamedAttribute(TYPE)
                }
                : null;

            return new StoredProcedure()
            {
                Name = name,
                Method = method,
                Parameters = parameters,
                ElementType = elementType,
                Return = funcReturn
            };
        }

        public DbmlDatabse ParseDbmlDatabase(XElement databaseElement)
        {
            Trace.Assert(databaseElement.Name.LocalName == DATABASE);

            _dataBase = new DbmlDatabse();

            var tableElements = databaseElement.NamedDescendants(TABLE);

            _dataBase.Tables = tableElements.Select(t => ParseTableElement(t)).ToHashSet();

            _dataBase.TypeTableSet = _dataBase.Tables.ToDictionary(t => t.TypeName);

            var tableFunctions = databaseElement.NamedDescendants(FUNCTION)
                .Where(e => e.NamedAttribute(IS_COMPOSABLE) == "true")
                .Where(e => e.NamedDescendants(ELEMENT_TYPE).Any());

            _dataBase.TableFunctions = tableFunctions.Select(tf => ParseTableFunctionElement(tf)).ToHashSet();

            var scalarFuncions = databaseElement.NamedDescendants(FUNCTION)
                .Where(e => e.NamedAttribute(IS_COMPOSABLE) == "true")
                .Where(e => e.NamedDescendants(RETURN).Any());

            _dataBase.ScalarFunctions = scalarFuncions.Select(cf => ParseScalarFunctionElement(cf)).ToHashSet();

            var storedProcedures = databaseElement.NamedDescendants(FUNCTION)
                .Where(e => e.NamedAttribute(IS_COMPOSABLE) != "true");

            _dataBase.StoredProcedures = storedProcedures.Select(sp => ParseStoredProcedureElement(sp)).ToHashSet();

            UpdateDbColumnAttributes(_dataBase);

            UpdateDbTableAttributes(_dataBase);

            _schemaHelper.AssignRelationAttributes(_dataBase);

            _schemaHelper.FillFluentRequredList(_dataBase);

            return _dataBase;
        }

        private void UpdateDbTableAttributes(DbmlDatabse dataBase)
        {
            foreach (var table in dataBase.Tables)
            {
                if (table.Columns.Count(c => c.Attributes.IsPrimaryKey) > 1)
                {
                    table.Attributes.TableKeyType = TableKeyType.CompositeKey;
                    continue;
                }

                if (table.Columns.Count(c => c.Attributes.IsPrimaryKey) == 1)
                {
                    table.Attributes.TableKeyType = TableKeyType.OneKey;
                    continue;
                }

                table.Attributes.TableKeyType = TableKeyType.KeyLess;
            }
        }

        private void UpdateDbColumnAttributes(DbmlDatabse dataBase)
        {
            foreach (var table in dataBase.Tables)
            {
                foreach (var column in table.Columns)
                {
                    if (column.IsPrimaryKey == "true")
                    {
                        column.Attributes.IsPrimaryKey = true;
                    }

                    if (column.IsDbGenerated == "true")
                    {
                        column.Attributes.IsDbGenerated = true;
                    }

                    if (column.DbType.EndsWith("IDENTITY", System.StringComparison.OrdinalIgnoreCase))
                    {
                        column.Attributes.IsIdentity = true;
                    }

                    column.Attributes.IsRequired = column.CanBeNull != "true";
                }
            }
        }
    }
}
