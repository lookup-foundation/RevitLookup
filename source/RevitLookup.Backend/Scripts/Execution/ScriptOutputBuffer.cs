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

#if NET
using System.Text;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Represents the output of a script that the client hasn't received.
/// </summary>
internal sealed class ScriptOutputBuffer
{
    /// <summary>
    ///     The number of characters after which the script waits for the client.
    /// </summary>
    /// <remarks>The value is the <see href="https://man7.org/linux/man-pages/man7/pipe.7.html">capacity of a pipe</see> in Linux, where a program waits in the same way.</remarks>
    private const int MaxLength = 65_536;

    private readonly CancellationToken _cancellationToken;
    private readonly object _lock = new();
    private readonly List<ScriptOutput> _outputs = [];
    private readonly SemaphoreSlim _signal = new(0);
    private readonly StringBuilder _text = new();

    private bool _isCompleted;
    private bool _isErrorText;
    private int _length;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScriptOutputBuffer" /> class.
    /// </summary>
    /// <param name="cancellationToken">The token that is canceled when the client ends the run.</param>
    public ScriptOutputBuffer(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        cancellationToken.Register(PulseAll);
    }

    /// <summary>
    ///     Adds a text and waits if the client is slower than the script.
    /// </summary>
    /// <param name="text">The text with its line breaks.</param>
    /// <param name="isError"><see langword="true" /> for the standard error; otherwise, <see langword="false" />.</param>
    /// <remarks>Any thread can call the method. After the end of the run, the method ignores the text.</remarks>
    public void Write(ReadOnlySpan<char> text, bool isError)
    {
        lock (_lock)
        {
            if (text.IsEmpty || !WaitForClient())
            {
                return;
            }

            if (_isErrorText != isError)
            {
                AddText();
                _isErrorText = isError;
            }

            _text.Append(text);
            AddLength(text.Length);
        }
    }

    /// <summary>
    ///     Adds an object or a message and waits if the client is slower than the script.
    /// </summary>
    /// <param name="output">The output.</param>
    /// <remarks>The script waits at its next output until the client receives this one.</remarks>
    public void Write(ScriptOutput output)
    {
        lock (_lock)
        {
            if (WaitForClient())
            {
                AddText();
                _outputs.Add(output);
                AddLength(MaxLength);
            }
        }
    }

    /// <summary>
    ///     Marks the end of the run.
    /// </summary>
    public void Complete()
    {
        lock (_lock)
        {
            _isCompleted = true;
            Monitor.PulseAll(_lock);
        }

        _signal.Release();
    }

    /// <summary>
    ///     Reads the output until the end of the run.
    /// </summary>
    /// <returns>The output in the order of the calls. One item contains the texts that the script wrote since the previous request.</returns>
    public async IAsyncEnumerable<ScriptOutput> ReadAllAsync()
    {
        while (true)
        {
            await _signal.WaitAsync(_cancellationToken).ConfigureAwait(false);
            var outputs = Take(out var isCompleted);

            foreach (var output in outputs)
            {
                yield return output;
            }

            if (isCompleted)
            {
                yield break;
            }
        }
    }

    private ScriptOutput[] Take(out bool isCompleted)
    {
        lock (_lock)
        {
            AddText();
            ScriptOutput[] outputs = [.._outputs];
            _outputs.Clear();
            _length = 0;
            isCompleted = _isCompleted;
            Monitor.PulseAll(_lock);

            return outputs;
        }
    }

    private bool WaitForClient()
    {
        while (_length >= MaxLength && !IsEnded())
        {
            Monitor.Wait(_lock);
        }

        return !IsEnded();
    }

    private bool IsEnded()
    {
        return _isCompleted || _cancellationToken.IsCancellationRequested;
    }

    private void PulseAll()
    {
        lock (_lock)
        {
            Monitor.PulseAll(_lock);
        }
    }

    private void AddLength(int length)
    {
        if (_length == 0)
        {
            _signal.Release();
        }

        _length += length;
    }

    private void AddText()
    {
        if (_text.Length == 0)
        {
            return;
        }

        var text = _text.ToString();
        _outputs.Add(_isErrorText ? new ErrorOutput { Text = text } : new TextOutput { Text = text });
        _text.Clear();
    }
}
#endif
