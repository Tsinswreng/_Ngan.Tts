namespace Ngan.Tts.Core.Infra;

public interface IMk<T>
	where T : class
{
	static abstract T Mk();
}
