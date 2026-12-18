namespace Twain.Core.Plugin;

public interface IAutoWikiBrowserForm
{
    Session TheSession { get; }

}

/// <summary>
/// This interface allows plugins to manipulate AWB UI elements. Members can be added without breaking plugins,
/// since plugins use but don't implement the interface. Removing members is to be avoided if at all possible.
/// </summary>
[CLSCompliant(true)]
public interface IAutoWikiBrowser : IAutoWikiBrowserForm
{
}