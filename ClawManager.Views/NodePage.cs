using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace ClawManager.Views;

public class NodePage : UserControl
{
	public NodePage()
	{
		BuildLayout();
	}

	private void BuildLayout()
	{
		StackPanel root = new StackPanel();
		root.Children.Add(ActionButton("Refresh", "RefreshAllCommand"));
		root.Children.Add(ActionButton("Connect Tailscale", "ConnectTailscaleCommand"));
		root.Children.Add(ActionButton("Restart Node", "RestartNodeCommand"));
		root.Children.Add(ActionButton("Check Gateway", "CheckGatewayCommand"));
		root.Children.Add(ActionButton("Run Doctor", "RunDoctorCommand"));

		root.Children.Add(StatusLine("Tailscale", "TailscaleStatus"));
		root.Children.Add(StatusLine("Node", "NodeStatus"));
		root.Children.Add(StatusLine("Gateway", "GatewayStatus"));

		TextBlock message = new TextBlock
		{
			Foreground = Brush("#aeb0cf"),
			Margin = new Thickness(0, 14, 0, 8),
			TextWrapping = TextWrapping.Wrap
		};
		message.SetBinding(TextBlock.TextProperty, new Binding("StatusMessage"));
		root.Children.Add(message);

		TextBox output = new TextBox
		{
			MinHeight = 150,
			IsReadOnly = true,
			TextWrapping = TextWrapping.Wrap,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Background = Brush("#11111f"),
			Foreground = Brush("#e6e7ff"),
			BorderThickness = new Thickness(0),
			Padding = new Thickness(8)
		};
		output.SetBinding(TextBox.TextProperty, new Binding("VpsNodesInfo") { Mode = BindingMode.OneWay });
		root.Children.Add(output);
		Content = root;
	}

	private static Button ActionButton(string text, string commandPath)
	{
		Button button = new Button
		{
			Content = text,
			Height = 34,
			Margin = new Thickness(0, 0, 0, 8),
			Background = Brush("#5b5d73"),
			Foreground = Brushes.White,
			FontWeight = FontWeights.Bold,
			BorderThickness = new Thickness(0)
		};
		button.SetBinding(Button.CommandProperty, new Binding(commandPath));
		return button;
	}

	private static TextBlock StatusLine(string label, string bindingPath)
	{
		TextBlock block = new TextBlock
		{
			Foreground = Brushes.White,
			Margin = new Thickness(0, 8, 0, 0)
		};
		block.SetBinding(TextBlock.TextProperty, new Binding(bindingPath) { StringFormat = label + ": {0}" });
		return block;
	}

	private static Brush Brush(string color)
	{
		return (Brush)new BrushConverter().ConvertFromString(color)!;
	}
}
