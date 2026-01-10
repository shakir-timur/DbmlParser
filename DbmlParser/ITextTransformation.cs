using System;

namespace DbmlParser
{
    public interface ITextTransformation
    {
        void Write(string line);
        void WriteLine(string line);
        IDisposable StartIndent();
        IDisposable StartBlock();
    }
}
