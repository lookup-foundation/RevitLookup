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

#if NET11_0_OR_GREATER
using System.Globalization;
using Microsoft.Extensions.Logging;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.ServiceDefaults.Logging;

/// <summary>
///     Represents the logger provider that writes the log of the process to files.
/// </summary>
/// <remarks>
///     <para>The file contains each record before the call of the logger returns, and the last records before a crash are in the file.</para>
///     <para>The process continues without a log if the file isn't writable.</para>
/// </remarks>
[ProviderAlias("File")]
internal sealed class FileLoggerProvider : ILoggerProvider
{
    private const long MaxFileLength = 10 * 1024 * 1024;
    private const int MaxFileCount = 5;

    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(7);

    private readonly string _fileNamePrefix;
    private readonly string _folder;
    private readonly Lock _lock = new();
    private readonly string _processName;
    private readonly TimeProvider _timeProvider;
    private int _fileIndex;
    private bool _isDisposed;
    private StreamWriter? _writer;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FileLoggerProvider" /> class.
    /// </summary>
    /// <param name="fileNamePrefix">The start of the name of each file.</param>
    /// <param name="productFolder">The folder of the product.</param>
    /// <param name="timeProvider">The clock of the records and the file names.</param>
    public FileLoggerProvider(string fileNamePrefix, ProductFolderOptions productFolder, TimeProvider timeProvider)
    {
        _fileNamePrefix = fileNamePrefix;
        _folder = productFolder.LogPath;
        _timeProvider = timeProvider;
        _processName = string.Create(CultureInfo.InvariantCulture, $"{fileNamePrefix}-{timeProvider.GetUtcNow():yyyyMMdd-HHmmss}-{Environment.ProcessId}");
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(this, categoryName);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_lock)
        {
            _isDisposed = true;
            CloseFile();
        }
    }

    private void Write(LogLevel level, string categoryName, string message, Exception? exception)
    {
        lock (_lock)
        {
            if (_isDisposed)
            {
                return;
            }

            try
            {
                var writer = OpenFile();
                writer.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_timeProvider.GetUtcNow():O} [{level}] {categoryName}: {message}"));

                if (exception is not null)
                {
                    writer.WriteLine(exception);
                }
            }
            catch (Exception fileException) when (fileException is IOException or UnauthorizedAccessException)
            {
                CloseFile();
            }
        }
    }

    private void CloseFile()
    {
        try
        {
            _writer?.Dispose();
        }
        catch (IOException)
        {
            // The writer writes its buffer again and closes the file after a failure
        }

        _writer = null;
    }

    private StreamWriter OpenFile()
    {
        if (_writer is { BaseStream.Length: < MaxFileLength })
        {
            return _writer;
        }

        if (_writer is null)
        {
            Directory.CreateDirectory(_folder);
            DeleteExpiredFiles();
        }
        else
        {
            _writer.Dispose();
            _fileIndex++;
            File.Delete(GetFilePath(_fileIndex - MaxFileCount));
        }

        var stream = new FileStream(GetFilePath(_fileIndex), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        _writer = new StreamWriter(stream)
        {
            AutoFlush = true
        };

        return _writer;
    }

    private void DeleteExpiredFiles()
    {
        var expirationTime = _timeProvider.GetUtcNow().UtcDateTime - RetentionPeriod;

        foreach (var file in new DirectoryInfo(_folder).EnumerateFiles($"{_fileNamePrefix}-*.log"))
        {
            if (file.LastWriteTimeUtc < expirationTime)
            {
                file.Delete();
            }
        }
    }

    private string GetFilePath(int index)
    {
        return Path.Combine(_folder, string.Create(CultureInfo.InvariantCulture, $"{_processName}.{index}.log"));
    }

    /// <summary>
    ///     Represents the logger of one category.
    /// </summary>
    /// <param name="provider">The provider with the file.</param>
    /// <param name="categoryName">The name of the category.</param>
    private sealed class FileLogger(FileLoggerProvider provider, string categoryName) : ILogger
    {
        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel is not LogLevel.None;
        }

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                provider.Write(logLevel, categoryName, formatter(state, exception), exception);
            }
        }
    }
}
#endif
