// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Errors;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector.Editing;

/// <summary>
///     Represents the field in which a person changes a value.
/// </summary>
/// <param name="write">The function that writes the text to the model.</param>
/// <remarks>Revit validates the text in the transaction of the change. If Revit rejects it, the field shows the reason, and the model has the previous value.</remarks>
internal sealed partial class ValueEditor(Func<string, CancellationToken, Task> write) : ObservableObject, INotifyDataErrorInfo
{
    private readonly CancellationTokenSource _writing = new();

    /// <summary>
    ///     An event that is raised when Revit has the new value or a person cancels the change.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    ///     An event that is raised when the open object disappears during the change.
    /// </summary>
    public event EventHandler<Exception>? Failed;

    /// <inheritdoc />
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>
    ///     Gets the name of the member.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the text before the change, or <see langword="null" /> if the objects have different values.
    /// </summary>
    public required string? InitialText { get; init => Text = field = value; }

    /// <summary>
    ///     Gets the names that the member accepts, or <see langword="null" /> if it accepts a text.
    /// </summary>
    public required IReadOnlyList<string>? Options { get; init; }

    /// <summary>
    ///     Gets the text of the empty field.
    /// </summary>
    public required string? Placeholder { get; init; }

    /// <summary>
    ///     Gets or sets the new text.
    /// </summary>
    [ObservableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    ///     Gets a value indicating whether Revit writes the text.
    /// </summary>
    [ObservableProperty]
    public partial bool IsWriting { get; private set; }

    /// <summary>
    ///     Gets the reason why Revit rejected the text, or <see langword="null" />.
    /// </summary>
    public string? Error { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the change is complete or cancelled.
    /// </summary>
    [ObservableProperty]
    public partial bool IsClosed { get; private set; }

    /// <inheritdoc />
    public bool HasErrors => Error is not null;

    /// <inheritdoc />
    public IEnumerable GetErrors(string? propertyName)
    {
        return Error is not null && propertyName is null or "" or nameof(Text) ? new[] { Error } : Array.Empty<string>();
    }

    /// <summary>
    ///     Writes the text to the model.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The unchanged text closes the field without a transaction.</remarks>
    public async Task CommitAsync()
    {
        if (IsClosed || IsWriting)
        {
            return;
        }

        if (Text is null || Text == InitialText)
        {
            Close();
            return;
        }

        IsWriting = true;
        ShowError(null);

        try
        {
            await write(Text, _writing.Token);
            Close();
        }
        catch (OperationCanceledException) when (_writing.IsCancellationRequested)
        {
        }
        catch (RemoteRpcException exception) when (exception.DeserializedErrorData is not (ObjectDeletedError or DocumentClosedError))
        {
            ShowError(exception.UserMessage);
        }
        catch (Exception exception)
        {
            Close();
            Failed?.Invoke(this, exception);
        }

        IsWriting = false;
    }

    /// <summary>
    ///     Closes the field without a change of the model.
    /// </summary>
    /// <remarks>If Revit already runs the transaction, the model has the new value.</remarks>
    public void Cancel()
    {
        _writing.Cancel();
        Close();
    }

    partial void OnTextChanged(string? value)
    {
        ShowError(null);
    }

    private void ShowError(string? error)
    {
        if (error != Error)
        {
            Error = error;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Text)));
        }
    }

    private void Close()
    {
        if (!IsClosed)
        {
            IsClosed = true;
            ShowError(null);
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }
}
