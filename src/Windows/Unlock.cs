using System.Security.Cryptography;

namespace JitVault.Desktop;

internal sealed partial class Shell
{
    // Implemented only in the opt-in view checks. The release compiler removes these calls.
    partial void OnUnlockForm(AccessFields fields, Action submit);
    partial void BeforeAccountDisplay();

    private string OpenError(Exception error, bool local) => error switch
    {
        UnlockException or ChangedFileException => AccessError(error, local),
        FileNotFoundException or DirectoryNotFoundException =>
            T("The file moved or no longer exists. Select it again.", "파일 위치를 확인하고 다시 선택하세요."),
        UnauthorizedAccessException =>
            T("Check write access to the vault and its folder.", "보관함과 해당 폴더에 쓰기 권한이 있는지 확인하세요."),
        IOException => T("Close other copies of this vault and check disk access. [OPEN-IO]",
            "다른 창의 보관함을 닫고 디스크 접근 권한을 확인하세요. [OPEN-IO]"),
        _ => T("Could not open the vault. Try again.", "보관함을 열지 못했습니다. 다시 시도하세요.") +
            $" [OPEN-{error.HResult:X8}]"
    };

    private void StartUnlock(string path, bool create, bool local, byte[] password, Action<Exception> failed)
    {
        var queue = root.DispatcherQueue;
        // Only the storage layer runs on the worker. Always use the window's dispatcher
        // for the handoff, even if a picker returned without a synchronization context.
        _ = Task.Run(() =>
        {
            VaultSession? result = null;
            Exception? failure = null;
            try
            {
                result = local
                    ? (create ? VaultSession.CreateLocal(path, UserKeys) : VaultSession.OpenLocal(path, UserKeys))
                    : (create ? VaultSession.Create(path, password) : VaultSession.Open(path, password));
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                failure = error;
            }
            finally { CryptographicOperations.ZeroMemory(password); }

            bool posted = false;
            try
            {
                posted = queue.TryEnqueue(() =>
                {
                    busy = false;
                    if (closed || vault != null)
                    {
                        result?.Dispose();
                        return;
                    }

                    try
                    {
                        if (failure != null)
                        {
                            failed(failure);
                            return;
                        }

                        vault = result!;
                        selectedPath = path;
                        selectedLocal = vault.IsLocal;
                        creating = false;
                        lastInput = Environment.TickCount64;
                        BeforeAccountDisplay();
                        ShowPage(Section.Accounts);
                    }
                    catch (Exception error) when (error is not OutOfMemoryException)
                    {
                        // Drop the key before returning to the locked screen. Do not issue
                        // another write for a failed transition or expose exception details.
                        vault = null;
                        result?.Dispose();
                        Welcome();
                        Notify(T("Could not display the vault. It is locked.",
                            "보관함을 표시하지 못해 잠금 상태로 돌아왔습니다.") + $" [VIEW-{error.HResult:X8}]");
                    }
                });
            }
            finally
            {
                if (!posted) result?.Dispose();
            }
        });
    }
}
