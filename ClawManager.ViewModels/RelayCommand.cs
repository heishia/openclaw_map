using System;
using System.Windows.Input;

namespace ClawManager.ViewModels;

public class RelayCommand : ICommand
{
	private readonly Action<object?> _execute;

	private readonly Func<object?, bool>? _canExecute;

	public event EventHandler? CanExecuteChanged
	{
		add
		{
			CommandManager.RequerySuggested += value;
		}
		remove
		{
			CommandManager.RequerySuggested -= value;
		}
	}

	public RelayCommand(Action execute)
		: this((Action<object?>)delegate
		{
			execute();
		}, (Func<object?, bool>?)null)
	{
	}

	public RelayCommand(Action execute, Func<bool> canExecute)
		: this(delegate
		{
			execute();
		}, (object? _) => canExecute())
	{
	}

	public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
	{
		_execute = execute;
		_canExecute = canExecute;
	}

	public bool CanExecute(object? parameter)
	{
		return _canExecute?.Invoke(parameter) ?? true;
	}

	public void Execute(object? parameter)
	{
		_execute(parameter);
	}
}
