using MacroDeck.Sdk.Ui;
using MacroDeck.Ui.Model.Events;
using MacroDeck.Ui.Model.Patches;
using MacroDeck.Ui.Model.Nodes;
using MacroDeck.Ui.Runtime;

namespace AnimatedWeather;

/// <summary>Adapts a <see cref="UiView"/> to <see cref="IUiSession"/>, as in the SDK's "Serving a view" docs.</summary>
internal sealed class ViewSession : IUiSession
{
	private readonly UiView _view;
	private readonly IAsyncDisposable? _owned;

	/// <param name="owned">Disposed with the session, such as a tile's weather subscription.</param>
	public ViewSession(UiView view, IAsyncDisposable? owned = null)
	{
		_view = view;
		_owned = owned;
		_view.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
		_view.HandlerFaulted += (_, fault)
			=> Faulted?.Invoke(this, new UiSessionFaultedEventArgs(fault.Exception.Message, fault.Exception));
	}

	public event EventHandler? Changed;

	public event EventHandler<UiSessionFaultedEventArgs>? Faulted;

	public UiTree BuildTree() => _view.Tree;

	public IReadOnlyList<UiPatch> DrainPatches() => _view.DrainPatches();

	public void Dispatch(UiEvent uiEvent) => _view.Dispatch(uiEvent);

	public async ValueTask DisposeAsync()
	{
		_view.Dispose();
		if (_owned is not null)
		{
			await _owned.DisposeAsync().ConfigureAwait(false);
		}
	}
}
