using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace DbmlParser
{
    public class TemplateWriter
    {
        private readonly ITextTransformation tt;
        private const string ContextClassName = "EfCoreContext";

        private readonly Dictionary<string, string> Aliases = new Dictionary<string, string>()
        {
            ["bool"] = "System.Boolean",
            ["byte"] = "System.Byte",
            ["sbyte"] = "System.SByte",
            ["char"] = "System.Char",
            ["decimal"] = "System.Decimal",
            ["double"] = "System.Double",
            ["float"] = "System.Single",
            ["int"] = "System.Int32",
            ["uint"] = "System.UInt32",
            ["long"] = "System.Int64",
            ["ulong"] = "System.UInt64",
            ["object"] = "System.Object",
            ["short"] = "System.Int16",
            ["ushort"] = "System.UInt16",
            ["string"] = "System.String",
            ["DayOfWeek"] = "System.DayOfWeek" // not alias, but can be used here
        };

        private readonly Dictionary<string, string> ReverseAliases = new Dictionary<string, string>()
        {
            ["System.Boolean"] = "bool",
            ["System.Byte"] = "byte",
            ["System.SByte"] = "sbyte",
            ["System.Char"] = "char",
            ["System.Decimal"] = "decimal",
            ["System.Double"] = "double",
            ["System.Single"] = "float",
            ["System.Int32"] = "int",
            ["System.UInt32"] = "uint",
            ["System.Int64"] = "long",
            ["System.UInt64"] = "ulong",
            ["System.Object"] = "object",
            ["System.Int16"] = "short",
            ["System.UInt16"] = "ushort",
            ["System.String"] = "string",
        };

        readonly List<string> ReplaceWords = new List<string> { "NOT NULL", "IDENTITY", "NULL" };

        readonly HashSet<KeyValuePair<string, string>> NoNeedTypeAttrPairs = new HashSet<KeyValuePair<string, string>>()
        {
            new KeyValuePair<string, string>("int", "int"),
            new KeyValuePair<string, string>("bool", "bit"),
            new KeyValuePair<string, string>("byte", "tinyint"),
            new KeyValuePair<string, string>("long", "bigint"),
            new KeyValuePair<string, string>("int?", "int"),
            new KeyValuePair<string, string>("bool?", "bit"),
            new KeyValuePair<string, string>("byte?", "tinyint"),
            new KeyValuePair<string, string>("long?", "bigint"),
        };

        private readonly Dictionary<string, Type> NonPrimitiveTypes = new Dictionary<string, Type>();

        public TemplateWriter(ITextTransformation t4)
        {
            this.tt = t4;

            NonPrimitiveTypes.Add("System.Xml.Linq.XElement", typeof(System.Xml.Linq.XElement));
            NonPrimitiveTypes.Add("System.Data.Linq.ChangeAction", typeof(System.Data.Linq.ChangeAction));
            NonPrimitiveTypes.Add("System.Data.Linq.Binary", typeof(System.Data.Linq.Binary));
        }

        public void WriteTable(Table table)
        {
            WriteTableNameAttribut(table);

            tt.WriteLine($"public partial class {table.TypeName}");

            using (tt.StartBlock())
            using (tt.StartIndent())
            {
                foreach (var c in table.Columns)
                {
                    WriteColumn(c);
                    tt.WriteLine("");
                }

                WriteRefencedProperties(table);

                WriteConstructor(table);
            }

            tt.WriteLine("");
            tt.WriteLine("");
        }

        private void WriteConstructor(Table table)
        {
            if (table.Associations.Any(a => a.IsForeignKey != true))
            {
                tt.WriteLine("// ctor");
            }
            else
            {
                return;
            }

            tt.WriteLine($"public {table.TypeName}()");

            using (tt.StartBlock())
            using (tt.StartIndent())
            {
                foreach (var association in table.Associations.Where(a => a.IsForeignKey != true))
                {
                    var type = association.TypeName;
                    var member = association.Member;

                    if (!(association.Cardinality == Cardinality.One))
                    {
                        tt.WriteLine($"{member} = new HashSet<{type}>();");
                    }
                }

            }

            tt.WriteLine("");
        }

        private void WriteTableNameAttribut(Table table)
        {
            var schemaAndName = table.Name.Split('.');

            tt.WriteLine($@"[Table(""{schemaAndName[1]}"", Schema = ""{schemaAndName[0]}"")]");
        }

        private void WriteColumn(Column c)
        {
            if (c.Attributes.IsPrimaryKey)
            {
                tt.WriteLine("[Key]");
            }

            if (c.Attributes.IsRequired && !(c.Table.Attributes.IsOneKey && c.Attributes.IsPrimaryKey))
            {
                tt.WriteLine("[Required]");
            }

            WriteIsGeneratedAttribute(c);

            WriteColumnDbAttributes(c);

            tt.WriteLine($"public {GetColumnType(c)} {c.Member} {{ get; set; }}");
        }

        private void WriteIsGeneratedAttribute(Column c)
        {
            if (c.Table.Attributes.IsOneKey && c.IsPrimaryKey == "true" && c.IsDbGenerated != "true")
            {
                tt.WriteLine("[DatabaseGenerated(DatabaseGeneratedOption.None)]");
            }
        }

        private void WriteColumnDbAttributes(Column c)
        {
            string dbtype = c.DbType;

            ReplaceWords.ForEach(w => dbtype = dbtype.Replace(w, "").Trim());

            string sysType = GetColumnType(c);

            bool noNeedType = NoNeedTypeAttrPairs.Any(kvp => kvp.Key.Equals(sysType, StringComparison.OrdinalIgnoreCase) && kvp.Value.Equals(dbtype, StringComparison.OrdinalIgnoreCase));
            bool noNeedName = c.Name == c.Member;

            if (noNeedName && noNeedType) { return; }

            if (noNeedType)
            {
                tt.WriteLine($@"[Column(""{c.Name}"")]");
            }
            else if (noNeedName)
            {
                tt.WriteLine($@"[Column(TypeName = ""{dbtype}"")]");
            }
            else
            {
                tt.WriteLine($@"[Column(""{c.Name}"", TypeName = ""{dbtype}"")]");
            }
        }

        // mainly to assign nullable to valuetypes
        private string GetColumnType(Column column)
        {
            string sysType = GetTypeStringFromTypeName(column.Type, column.CanBeNull == "true");

            return sysType;
        }

        private string GetTypeStringFromTypeName(string sysType, bool isNullable = false)
        {
            if (sysType.EndsWith("?"))
            {
                return sysType.Replace("global::", "");
            }

            if (sysType.StartsWith("System.Nullable<"))
            {
                sysType = sysType.Replace("System.Nullable<", "").Replace(">", "?");
                return sysType.Replace("global::", "");
            }

            if (sysType.Contains("global::"))
            {
                sysType = sysType.Replace("global::", "");
                return isNullable ? $"{sysType}?" : sysType;
            }

            if (Aliases.ContainsKey(sysType))
            {
                sysType = Aliases[sysType];
            }

            var type = Type.GetType(sysType) ?? TryGetType(sysType) ?? throw new KeyNotFoundException(sysType);

            if (ReverseAliases.TryGetValue(sysType, out string alias))
            {
                sysType = alias;
            }

            if (type.IsValueType && isNullable)
            {
                return $"{sysType}?";
            }

            return sysType;
        }

        private Type TryGetType(string typeStr)
        {
            try
            {
                var key = NonPrimitiveTypes.Keys.Single(k => k.EndsWith(typeStr));

                return NonPrimitiveTypes[key];

                throw new ArgumentException($"Type not found! {typeStr}");
            }
            catch (Exception ex)
            {
                throw new Exception($"{ex.Message}; {typeStr}", ex);
            }
        }

        private void WriteRefencedProperties(Table table)
        {
            if (table.Associations.Any())
            {
                tt.WriteLine("// refs");
            }

            foreach (var association in table.Associations)
            {
                var type = association.TypeName;
                var member = association.Member;

                if (false) // will use fluent api for all relations
                {
                    WriteRelationAttributes(association);
                    WriteInversePropertyAttribute(association);
                }

                if (association.IsForeignKey == true
                    || association.Cardinality == Cardinality.One)
                {
                    tt.WriteLine($"public virtual {type} {member} {{ get; set; }}");
                }
                else
                {
                    tt.WriteLine($"public virtual ICollection<{type}> {member} {{ get; set; }}");
                }

                tt.WriteLine("");
            }
        }

        private void WriteRelationAttributes(Association association)
        {
            if (association.IsForeignKey == true)
            {
                tt.WriteLine($"[ForeignKey(\"{association.ThisKey}\")]");
            }
        }

        private void WriteInversePropertyAttribute(Association association)
        {
            string inversePropName = TryFindInverseAssociation(association)?.Member;

            if (!string.IsNullOrEmpty(inversePropName))
            {
                tt.WriteLine($"[InverseProperty(\"{inversePropName}\")]");
            }
        }

        private Association TryFindInverseAssociation(Association association)
        {
            try
            {
                var otherTypeName = association.TypeName;
                var otherTable = association.Table.DataBase.TypeTableSet[otherTypeName];

                var otherAss = otherTable.Associations.SingleOrDefault(a =>
                    // a.Name == association.Name && // can be different
                    a.ThisKey == association.OtherKey &&
                    a.OtherKey == association.ThisKey &&
                    a.TypeName == association.Table.TypeName);

                return otherAss;
            }
            catch (Exception ex)
            {
                throw new Exception($"{ex.Message}; {association}", ex);
            }
        }

        public void WriteFluentModelCreating(DbmlDatabse databse)
        {
            foreach (var fluentReqType in databse.FluentRequiredTypes)
            {
                if (fluentReqType.FluentRequrements.Contains(FluentRequirement.TypeConverter))
                {
                    WriteTypeConverterModelBuilder(fluentReqType.Table);
                }

                if (fluentReqType.FluentRequrements.Any(r => r != FluentRequirement.TypeConverter))
                {
                    tt.WriteLine($"modelBuilder.Entity<{fluentReqType.Table.TypeName}>(entity =>");

                    using (tt.StartBlock())
                    {
                        foreach (var fluentReq in fluentReqType.FluentRequrements)
                        {
                            switch (fluentReq)
                            {
                                case FluentRequirement.HasNoKey:
                                    WriteHasNoKeyModelBuilder();
                                    break;
                                case FluentRequirement.CompositeKey:
                                    WriteCompositeKeyModelBuilder(fluentReqType.Table);
                                    break;
                                case FluentRequirement.TypeConverter:
                                    break;
                                case FluentRequirement.ForeignKey:
                                    WriteForeignKeyFluent(fluentReqType.Table);
                                    break;
                                default:
                                    throw new ArgumentOutOfRangeException(nameof(FluentRequirement));
                            }
                        }
                    }

                    tt.WriteLine(");");
                }

                tt.WriteLine("");
            }
        }

        private void WriteForeignKeyFluent(Table table)
        {
            using (tt.StartIndent())
            {
                var associations = table.Associations;

                foreach (var association in associations)
                {
                    tt.WriteLine("// " + association.Name);

                    if (association.IsForeignKey == true)
                    {
                        WriteReferencingForeingKey(association);
                    }
                    else
                    {
                        WritePrincipalForeingKey(association);
                    }
                }
            }
        }

        private void WriteReferencingForeingKey(Association association)
        {
            try
            {
                Trace.Assert(association.IsForeignKey == true);

                var inverseAssociation = TryFindInverseAssociation(association);

                if (inverseAssociation == null)
                {
                    tt.WriteLine("// failed to find inverse association: " + association.Name);
                }

                var pkPropName = inverseAssociation?.Member ?? "";
                var fkGenericType = ""; // required for WithOne()

                tt.WriteLine($"entity.HasOne(e => e.{association.Member})");

                if (inverseAssociation?.Cardinality == Cardinality.One)
                {
                    fkGenericType = $"<{association.Table.TypeName}>";

                    var text = pkPropName == ""
                        ? $"    .WithOne()"
                        : $"    .WithOne(p => p.{pkPropName})";
                    tt.WriteLine(text);
                }
                else
                {
                    var text = pkPropName == ""
                        ? $"    .WithMany()"
                        : $"    .WithMany(p => p.{pkPropName})";
                    tt.WriteLine(text);
                }

                if (association.ThisKey.Contains(','))
                {
                    var keys = association.ThisKey.Split(',').Select(k => "e." + k);
                    var keyObject = string.Join(", ", keys);

                    tt.Write($"    .HasForeignKey{fkGenericType}(e => new {{ {keyObject} }})");
                }
                else
                {
                    tt.Write($"    .HasForeignKey{fkGenericType}(e => e.{association.ThisKey})");
                }

                if (association.DeleteOnNull == true || "CASCADE".Equals(association.DeleteRule, StringComparison.OrdinalIgnoreCase))
                {
                    tt.WriteLine("");
                    tt.WriteLine($"    .OnDelete(DeleteBehavior.Cascade);");
                }
                else if ("SET NULL".Equals(association.DeleteRule, StringComparison.OrdinalIgnoreCase))
                {
                    tt.WriteLine("");
                    tt.WriteLine($"    .OnDelete(DeleteBehavior.SetNull);");
                }
                else
                {
                    tt.WriteLine(";");
                }

                tt.WriteLine("");
            }
            catch (Exception ex)
            {
                ex = new Exception($"{ex.Message}: {association}", ex);
                throw ex;
            }
        }

        private void WritePrincipalForeingKey(Association association)
        {
            try
            {
                Trace.Assert(association.IsForeignKey != true);

                var inverseAssociation = TryFindInverseAssociation(association);

                if (inverseAssociation == null)
                {
                    tt.WriteLine("// failed to find inverse association: " + association.Name);
                }

                var pkPropName = inverseAssociation?.Member ?? "";
                var fkGenericType = ""; // required for WithOne()

                if (association.Cardinality == Cardinality.One)
                {
                    fkGenericType = inverseAssociation is null ? "" : $"<{association.TypeName}>";

                    tt.WriteLine($"entity.HasOne(e => e.{association.Member})");
                }
                else
                {
                    tt.WriteLine($"entity.HasMany(e => e.{association.Member})");
                }

                tt.WriteLine(pkPropName == ""
                    ? $"    .WithOne()"
                    : $"    .WithOne(p => p.{pkPropName})");

                if (inverseAssociation != null)
                {
                    if (inverseAssociation.ThisKey.Contains(','))
                    {
                        var keys = inverseAssociation.ThisKey.Split(',').Select(k => "e." + k);
                        var keyObject = string.Join(", ", keys);

                        tt.Write($"    .HasForeignKey{fkGenericType}(e => new {{ {keyObject} }})");
                    }
                    else
                    {
                        tt.Write($"    .HasForeignKey{fkGenericType}(e => e.{inverseAssociation.ThisKey})");
                    }

                    if (inverseAssociation.DeleteOnNull == true || "CASCADE".Equals(inverseAssociation.DeleteRule, StringComparison.OrdinalIgnoreCase))
                    {
                        tt.WriteLine("");
                        tt.WriteLine($"    .OnDelete(DeleteBehavior.Cascade);");
                    }
                    else if ("SET NULL".Equals(inverseAssociation.DeleteRule, StringComparison.OrdinalIgnoreCase))
                    {
                        tt.WriteLine("");
                        tt.WriteLine($"    .OnDelete(DeleteBehavior.SetNull);");
                    }
                    else
                    {
                        tt.WriteLine(";");
                    }
                }

                tt.WriteLine("");
            }
            catch (Exception ex)
            {
                ex = new Exception($"{ex.Message}: {association}", ex);
                throw ex;
            }
        }

        private void WriteCompositeKeyModelBuilder(Table table)
        {
            var key = GetCompositeKeyBracketBody(table);

            tt.WriteLine($"    entity.HasKey(e => new {key});");
        }

        private string GetCompositeKeyBracketBody(Table table)
        {
            var keys = table.Columns.Where(c => c.IsPrimaryKey == "true").Select(c => $"e.{c.Member}");
            return $"{{ {string.Join(", ", keys)} }}";
        }

        private void WriteHasNoKeyModelBuilder()
        {
            tt.WriteLine("    entity.HasNoKey();");
            tt.WriteLine("");
        }

        private void WriteTypeConverterModelBuilder(Table table)
        {
            foreach (var col in table.Columns)
            {
                if (col.Type.EndsWith(".Binary"))
                {
                    tt.WriteLine("modelBuilder");
                    tt.WriteLine($"    .Entity<{table.TypeName}>()");
                    tt.WriteLine($"    .Property(e => e.{col.Member})");
                    tt.WriteLine($"    .HasConversion(binaryConverter);");

                    tt.WriteLine("");
                }

                if (col.Type.EndsWith(".XElement"))
                {
                    tt.WriteLine("modelBuilder");
                    tt.WriteLine($"    .Entity<{table.TypeName}>()");
                    tt.WriteLine($"    .Property(e => e.{col.Member})");
                    tt.WriteLine($"    .HasConversion(xElementConverter);");

                    tt.WriteLine("");
                }
            }
        }

        // wasn't used
        public void WriteFunctionsModelBuilderPart(DbmlDatabse databse)
        {
            foreach (var func in databse.ScalarFunctions)
            {
                WriteFunctionModelBuilder(func);
            }
        }

        private void WriteFunctionModelBuilder(ScalarFunction scalarFunction)
        {
            tt.WriteLine($"modelBuilder");
            tt.WriteLine($"    .HasDbFunction(typeof({ContextClassName}).GetMethod(nameof({scalarFunction.Method}) {GetFunctionTypesArrayString(scalarFunction)}))");
            tt.WriteLine($"    .HasName(\"{scalarFunction.Name.Replace("dbo.", "")}\");");
            tt.WriteLine("");
        }

        private string GetFunctionTypesArrayString(ProcedureBase procedure)
        {
            var parameters = procedure.Parameters.Select(p => GetTypeStringFromTypeName(p.Type, false)).Select(ts => $"typeof({ts})");

            if (!parameters.Any()) { return ""; }

            var arrBody = string.Join(", ", parameters);

            return $", new[] {{ {arrBody} }}";
        }

        // don't use
        public void WriteFunctionsDeclarations(DbmlDatabse databse)
        {
            foreach (var func in databse.ScalarFunctions)
            {
                WriteScalarFunctionFunctionDeclaration(func);
            }
        }

        private void WriteScalarFunctionFunctionDeclaration(ScalarFunction func)
        {
            string returnType = GetTypeStringFromTypeName(func.Return.Type, true);

            tt.WriteLine($"public {returnType} {func.Method} ({GetFunctionParametersString(func)}) ");
            tt.WriteLine($"    => throw new InvalidOperationException(\"Sql function {func.Method} called as CLR\");");
            tt.WriteLine("");
        }

        private object GetFunctionParametersString(ScalarFunction func)
        {
            var parameters = func.Parameters.Select(p => $"{GetTypeStringFromTypeName(p.Type)} {p.Name}");
            return string.Join(", ", parameters);
        }
    }
}
