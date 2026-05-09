using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;
using ClawManager.ViewModels;

namespace ClawManager.Views;

public class MainWindow : Window
{
	private NodeViewModel? _nodeViewModel;
	private Grid _instancesPage = null!;
	private NodePage _nodePage = null!;
	private WindowState _previousWindowState = WindowState.Normal;

	public MainWindow()
	{
		Title = "OpenClaw Map";
		Width = 464;
		Height = 660;
		MinWidth = 420;
		MinHeight = 520;
		WindowStartupLocation = WindowStartupLocation.CenterScreen;
		Background = Brush("#1b1a2b");
		BuildLayout();
	}

	public void SetNodeViewModel(NodeViewModel vm)
	{
		_nodeViewModel = vm;
		_nodePage.DataContext = vm;
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		if (base.DataContext is MainViewModel mainViewModel)
		{
			mainViewModel.StopTimer();
		}
		_nodeViewModel?.StopTimer();
		base.OnClosing(e);
	}

	protected override void OnStateChanged(EventArgs e)
	{
		base.OnStateChanged(e);
		WindowState previousState = _previousWindowState;
		_previousWindowState = WindowState;
		if (WindowState == WindowState.Minimized)
		{
			MinimizeRunningInstances();
		}
		else if (previousState == WindowState.Minimized && WindowState == WindowState.Normal)
		{
			BringRunningInstancesToFront();
		}
	}

	private void MinimizeRunningInstances()
	{
		if (DataContext is MainViewModel vm)
		{
			vm.MinimizeRunningInstances();
		}
	}

	private void BringRunningInstancesToFront()
	{
		if (DataContext is not MainViewModel vm)
		{
			return;
		}
		vm.BringRunningInstancesToFront();
	}

	private void BuildLayout()
	{
		Grid root = new Grid { Margin = new Thickness(20) };
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		StackPanel nav = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0, 0, 0, 12)
		};
		Button instancesButton = NavButton("Instances");
		Button nodeButton = NavButton("Node Control");
		Button addInstanceButton = NavButton("+ Add");
		instancesButton.Click += delegate { ShowPage(instances: true); };
		nodeButton.Click += delegate { ShowPage(instances: false); };
		addInstanceButton.SetBinding(Button.CommandProperty, new Binding("AddInstanceCommand"));
		nav.Children.Add(instancesButton);
		nav.Children.Add(nodeButton);
		nav.Children.Add(addInstanceButton);
		root.Children.Add(nav);

		UniformGrid buttons = new UniformGrid
		{
			Columns = 2,
			Margin = new Thickness(0, 0, 0, 16)
		};
		buttons.Children.Add(CommandButton("Launch All", "LaunchAllCommand", true));
		buttons.Children.Add(CommandButton("Close All", "CloseAllCommand"));
		buttons.Children.Add(CommandButton("Minimize All", "MinimizeAllCommand"));
		buttons.Children.Add(CommandButton("Maximize All", "MaximizeAllCommand"));
		Grid.SetRow(buttons, 1);
		root.Children.Add(buttons);

		Border setupPanel = BuildSetupPanel();
		Grid.SetRow(setupPanel, 2);
		root.Children.Add(setupPanel);

		_instancesPage = BuildInstancesPage();
		Grid.SetRow(_instancesPage, 3);
		root.Children.Add(_instancesPage);

		_nodePage = new NodePage { Visibility = Visibility.Collapsed };
		Grid.SetRow(_nodePage, 3);
		root.Children.Add(_nodePage);

		TextBlock status = new TextBlock
		{
			Foreground = Brush("#8b8aa5"),
			FontSize = 12,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0, 12, 0, 0)
		};
		status.SetBinding(TextBlock.TextProperty, new Binding("StatusText"));
		Grid.SetRow(status, 4);
		root.Children.Add(status);
		Content = root;
	}

	private Border BuildSetupPanel()
	{
		Border panel = new Border
		{
			Background = Brush("#303048"),
			CornerRadius = new CornerRadius(9),
			Padding = new Thickness(14),
			Margin = new Thickness(0, 0, 0, 12)
		};
		panel.SetBinding(UIElement.VisibilityProperty, new Binding("SetupPanelVisible") { Converter = new BooleanToVisibilityConverter() });

		StackPanel stack = new StackPanel();
		stack.Children.Add(new TextBlock
		{
			Text = "Telegram 실행 환경을 준비하는 중입니다.",
			Foreground = Brushes.White,
			FontWeight = FontWeights.Bold,
			Margin = new Thickness(0, 0, 0, 6)
		});
		TextBlock message = new TextBlock
		{
			Foreground = Brush("#b9b8d0"),
			FontSize = 12,
			Margin = new Thickness(0, 0, 0, 8)
		};
		message.SetBinding(TextBlock.TextProperty, new Binding("SetupMessage"));
		stack.Children.Add(message);

		ProgressBar progress = new ProgressBar
		{
			Height = 8,
			Minimum = 0,
			Maximum = 100,
			Foreground = Brush("#86b5ff"),
			Background = Brush("#202039"),
			Margin = new Thickness(0, 0, 0, 10)
		};
		progress.SetBinding(RangeBase.ValueProperty, new Binding("SetupProgress") { Mode = BindingMode.OneWay });
		stack.Children.Add(progress);

		Button setupButton = CommandButton("Setup Now", "SetupCommand", true);
		setupButton.Height = 32;
		stack.Children.Add(setupButton);
		panel.Child = stack;
		return panel;
	}

	private Grid BuildInstancesPage()
	{
		Grid page = new Grid();
		page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

		ScrollViewer scroller = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			CanContentScroll = false
		};
		ItemsControl list = new ItemsControl();
		list.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Instances"));
		list.ItemTemplate = CreateInstanceTemplate();
		scroller.Content = list;
		page.Children.Add(scroller);
		return page;
	}

	private DataTemplate CreateInstanceTemplate()
	{
		FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
		border.SetValue(Border.BackgroundProperty, Brush("#303048"));
		border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
		border.SetValue(Border.PaddingProperty, new Thickness(14));
		border.SetValue(Border.MarginProperty, new Thickness(0, 0, 0, 8));
		border.SetValue(FrameworkElement.ContextMenuProperty, CreateInstanceContextMenu());

		FrameworkElementFactory dock = new FrameworkElementFactory(typeof(DockPanel));
		dock.SetValue(DockPanel.LastChildFillProperty, true);
		dock.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

		FrameworkElementFactory dot = new FrameworkElementFactory(typeof(Border));
		dot.SetValue(DockPanel.DockProperty, Dock.Left);
		dot.SetValue(Border.WidthProperty, 12.0);
		dot.SetValue(Border.HeightProperty, 12.0);
		dot.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
		dot.SetValue(Border.BackgroundProperty, Brush("#9be89b"));
		dot.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);
		dot.SetValue(Border.MarginProperty, new Thickness(0, 0, 12, 0));
		dock.AppendChild(dot);

		FrameworkElementFactory close = new FrameworkElementFactory(typeof(Button));
		close.SetValue(DockPanel.DockProperty, Dock.Right);
		close.SetValue(Button.ContentProperty, "X");
		close.SetValue(Button.BackgroundProperty, Brush("#4a4a63"));
		close.SetValue(Button.ForegroundProperty, Brushes.White);
		close.SetValue(Button.FontWeightProperty, FontWeights.Bold);
		close.SetValue(Button.WidthProperty, 32.0);
		close.SetValue(Button.HeightProperty, 32.0);
		close.SetValue(Button.MarginProperty, new Thickness(6, 0, 0, 0));
		close.SetValue(Button.StyleProperty, RoundedButtonStyle(6));
		close.SetBinding(Button.CommandProperty, new Binding("CloseCommand"));
		dock.AppendChild(close);

		FrameworkElementFactory run = new FrameworkElementFactory(typeof(Button));
		run.SetValue(DockPanel.DockProperty, Dock.Right);
		run.SetValue(Button.ContentProperty, "Run");
		run.SetValue(Button.BackgroundProperty, Brush("#a9ee9f"));
		run.SetValue(Button.ForegroundProperty, Brushes.Black);
		run.SetValue(Button.FontWeightProperty, FontWeights.Bold);
		run.SetValue(Button.WidthProperty, 50.0);
		run.SetValue(Button.HeightProperty, 32.0);
		run.SetValue(Button.StyleProperty, RoundedButtonStyle(6));
		run.SetBinding(Button.CommandProperty, new Binding("LaunchCommand"));
		dock.AppendChild(run);

		FrameworkElementFactory textStack = new FrameworkElementFactory(typeof(StackPanel));

		FrameworkElementFactory title = new FrameworkElementFactory(typeof(TextBlock));
		title.SetBinding(TextBlock.TextProperty, new Binding("DisplayName"));
		title.SetValue(TextBlock.ForegroundProperty, Brushes.White);
		title.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
		title.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 0, 8));
		title.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(BeginNameEdit));
		textStack.AppendChild(title);

		FrameworkElementFactory nameBox = new FrameworkElementFactory(typeof(TextBox));
		nameBox.SetBinding(TextBox.TextProperty, new Binding("EditingName") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
		nameBox.SetBinding(UIElement.VisibilityProperty, new Binding("IsEditing") { Converter = new BooleanToVisibilityConverter() });
		nameBox.SetValue(TextBox.MarginProperty, new Thickness(0, -2, 8, 6));
		ApplyDarkTextBoxStyle(nameBox);
		nameBox.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(NameBoxKeyDown));
		nameBox.AddHandler(UIElement.LostFocusEvent, new RoutedEventHandler(NameBoxLostFocus));
		textStack.AppendChild(nameBox);

		FrameworkElementFactory link = new FrameworkElementFactory(typeof(TextBlock));
		link.SetBinding(TextBlock.TextProperty, new Binding("ChatLinkDisplay"));
		link.SetValue(TextBlock.ForegroundProperty, Brush("#8b8aa5"));
		link.SetValue(TextBlock.FontSizeProperty, 12.0);
		link.SetValue(TextBlock.CursorProperty, Cursors.Hand);
		link.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(ToggleLinkEdit));
		textStack.AppendChild(link);

		FrameworkElementFactory linkBox = new FrameworkElementFactory(typeof(TextBox));
		linkBox.SetBinding(TextBox.TextProperty, new Binding("ChatLink") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
		linkBox.SetBinding(UIElement.VisibilityProperty, new Binding("IsEditingLink") { Converter = new BooleanToVisibilityConverter() });
		linkBox.SetValue(TextBox.MarginProperty, new Thickness(0, 6, 8, 0));
		ApplyDarkTextBoxStyle(linkBox);
		linkBox.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(LinkBoxKeyDown));
		linkBox.AddHandler(UIElement.LostFocusEvent, new RoutedEventHandler(LinkBoxLostFocus));
		textStack.AppendChild(linkBox);
		dock.AppendChild(textStack);

		border.AppendChild(dock);
		return new DataTemplate { VisualTree = border };
	}

	private static ContextMenu CreateInstanceContextMenu()
	{
		ContextMenu menu = new ContextMenu
		{
			Background = Brush("#303048"),
			Foreground = Brushes.White,
			BorderBrush = Brush("#5b5d73")
		};
		menu.SetBinding(FrameworkElement.DataContextProperty, new Binding("PlacementTarget.DataContext")
		{
			RelativeSource = new RelativeSource(RelativeSourceMode.Self)
		});
		MenuItem deleteItem = new MenuItem
		{
			Header = "삭제",
			Foreground = Brushes.White,
			Background = Brush("#303048")
		};
		deleteItem.SetBinding(MenuItem.CommandProperty, new Binding("DeleteCommand"));
		menu.Items.Add(deleteItem);
		return menu;
	}

	private static void ApplyDarkTextBoxStyle(FrameworkElementFactory textBox)
	{
		textBox.SetValue(TextBox.BackgroundProperty, Brush("#202039"));
		textBox.SetValue(TextBox.ForegroundProperty, Brushes.White);
		textBox.SetValue(TextBox.CaretBrushProperty, Brushes.White);
		textBox.SetValue(TextBox.BorderBrushProperty, Brush("#5b5d73"));
		textBox.SetValue(TextBox.SelectionBrushProperty, Brush("#86b5ff"));
		textBox.SetValue(TextBox.PaddingProperty, new Thickness(6, 2, 6, 2));
	}

	private static Button NavButton(string text)
	{
		return new Button
		{
			Content = text,
			Width = 110,
			Height = 34,
			Margin = new Thickness(4),
			Background = Brush("#2f2f4a"),
			Foreground = Brush("#8fb5ff"),
			FontWeight = FontWeights.Bold,
			BorderThickness = new Thickness(0),
			Style = RoundedButtonStyle(7)
		};
	}

	private static Button CommandButton(string text, string commandPath, bool primary = false)
	{
		Button button = new Button
		{
			Content = text,
			Height = 38,
			Margin = new Thickness(4),
			Background = primary ? Brush("#86b5ff") : Brush("#5b5d73"),
			Foreground = Brushes.White,
			FontWeight = FontWeights.Bold,
			BorderThickness = new Thickness(0),
			Style = RoundedButtonStyle(7)
		};
		button.SetBinding(Button.CommandProperty, new Binding(commandPath));
		return button;
	}

	private void ShowPage(bool instances)
	{
		_instancesPage.Visibility = instances ? Visibility.Visible : Visibility.Collapsed;
		_nodePage.Visibility = instances ? Visibility.Collapsed : Visibility.Visible;
	}

	private static void BeginNameEdit(object sender, MouseButtonEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: InstanceViewModel vm })
		{
			vm.BeginEditCommand.Execute(null);
		}
	}

	private static void ToggleLinkEdit(object sender, MouseButtonEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: InstanceViewModel vm })
		{
			vm.ToggleLinkEditCommand.Execute(null);
		}
	}

	private static void NameBoxLostFocus(object sender, RoutedEventArgs e)
	{
		if (sender is TextBox { DataContext: InstanceViewModel vm })
		{
			vm.CommitEditCommand.Execute(null);
		}
	}

	private static void NameBoxKeyDown(object sender, KeyEventArgs e)
	{
		if (sender is not TextBox { DataContext: InstanceViewModel vm })
		{
			return;
		}
		if (e.Key == Key.Return)
		{
			vm.CommitEditCommand.Execute(null);
			e.Handled = true;
		}
		else if (e.Key == Key.Escape)
		{
			vm.CancelEditCommand.Execute(null);
			e.Handled = true;
		}
	}

	private static void LinkBoxLostFocus(object sender, RoutedEventArgs e)
	{
		if (sender is TextBox { DataContext: InstanceViewModel vm })
		{
			vm.IsEditingLink = false;
		}
	}

	private static void LinkBoxKeyDown(object sender, KeyEventArgs e)
	{
		if (sender is TextBox { DataContext: InstanceViewModel vm } && (e.Key == Key.Return || e.Key == Key.Escape))
		{
			vm.IsEditingLink = false;
			e.Handled = true;
		}
	}

	private static Brush Brush(string color)
	{
		return (Brush)new BrushConverter().ConvertFromString(color)!;
	}

	private static Style RoundedButtonStyle(double radius)
	{
		Style style = new Style(typeof(Button));
		ControlTemplate template = new ControlTemplate(typeof(Button));

		FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
		border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
		border.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
		border.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
		border.SetBinding(Border.BorderThicknessProperty, new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });

		FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
		content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
		content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
		border.AppendChild(content);

		template.VisualTree = border;
		style.Setters.Add(new Setter(Control.TemplateProperty, template));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 0, 8, 0)));
		style.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));
		return style;
	}
}
