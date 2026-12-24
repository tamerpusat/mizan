namespace Mizan.SharedKernel;

/// <summary>
/// Lets generic code, such as a pipeline behavior, create a failed response without knowing whether
/// the handler returns <see cref="Result"/> or <see cref="Result{T}"/>, and without reflection.
/// </summary>
public interface IFailureFactory<out TSelf>
    where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf Fail(Error error);
}
