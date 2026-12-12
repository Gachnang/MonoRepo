namespace Gachnang.Benchmarks.ReflectionSave;

public interface ITestInterfaceOne;

public interface ITestInterfaceTwo;

public interface ITestInterfaceThree;

public interface ITestInterfaceFour;

public interface ITestInterfaceFive;

public class TestTypeOne;

public class TestTypeTwo : ITestInterfaceOne, ITestInterfaceTwo;

public class TestTypeThree : ITestInterfaceThree, ITestInterfaceFour;

public class TestTypeFour : TestTypeOne, ITestInterfaceFive;

public class TestTypeFive : TestTypeThree, ITestInterfaceOne, ITestInterfaceTwo, ITestInterfaceFive;

[Flags]
public enum TestInterfaces : ushort
{
    None = 0,
    ITestInterfaceOne = 0b_0000_0001,
    ITestInterfaceTwo = 0b_0000_0010,
    ITestInterfaceThree = 0b_0000_0100,
    ITestInterfaceFour = 0b_0000_1000,
    ITestInterfaceFive = 0b_0001_0000,
}
