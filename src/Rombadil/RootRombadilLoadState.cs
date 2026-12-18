namespace Rombadil;

[Root]
public class RootRombadilLoadState(
    RootState state,
    RootScope root,
    RootScreen screen,
    RootFileDialogs dialogs,
    RombadilStartupRom startupRom) : State
{
    public override void Load()
    {
        var bytes = startupRom.Bytes;

        if (bytes == null)
        {
            var selected = dialogs.OpenFile([new("NES ROM", "nes")]);

            if (selected == null || !File.Exists(selected))
            {
                screen.Close();
                return;
            }

            bytes = File.ReadAllBytes(selected);
        }

        root.Scope<RombadilScope>()
            .With(new RombadilRom(bytes))
            .Run(x => x.Scope<RombadilLoaderScope>()
                .Run(x => x.Get<RombadilWindowLoader>().Run())
                .Run(x => x.Get<RombadilRuntimeLoader>().Run()))
            .Run(x => state.Current = x.New<RombadilRunState>());
    }
}
