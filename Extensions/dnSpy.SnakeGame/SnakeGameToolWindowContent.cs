using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Windows;
using System.Windows.Input;
using dnSpy.Contracts.Controls;
using dnSpy.Contracts.Extension;
using dnSpy.Contracts.Menus;
using dnSpy.Contracts.MVVM;
using dnSpy.Contracts.ToolWindows;
using dnSpy.Contracts.ToolWindows.App;

namespace dnSpy.SnakeGame {
	[ExportAutoLoaded]
	sealed class SnakeGameToolWindowLoader : IAutoLoaded {
		public static readonly RoutedCommand OpenSnakeGame = new RoutedCommand("OpenSnakeGame", typeof(SnakeGameToolWindowLoader));

		[ImportingConstructor]
		SnakeGameToolWindowLoader(IWpfCommandService wpfCommandService, IDsToolWindowService toolWindowService) {
			var cmds = wpfCommandService.GetCommands(ControlConstants.GUID_MAINWINDOW);
			cmds.Add(OpenSnakeGame, new RelayCommand(a => toolWindowService.Show(SnakeGameToolWindowContent.THE_GUID)));
			cmds.Add(OpenSnakeGame, ModifierKeys.Control | ModifierKeys.Alt, Key.S);
		}
	}

	[ExportMenuItem(OwnerGuid = MenuConstants.APP_MENU_VIEW_GUID, Header = "Snake Game", InputGestureText = "Ctrl+Alt+S", Group = MenuConstants.GROUP_APP_MENU_VIEW_WINDOWS, Order = 5000)]
	sealed class ViewSnakeGameCommand : MenuItemCommand {
		ViewSnakeGameCommand()
			: base(SnakeGameToolWindowLoader.OpenSnakeGame) {
		}
	}

	[Export(typeof(IToolWindowContentProvider))]
	sealed class SnakeGameToolWindowContentProvider : IToolWindowContentProvider {
		SnakeGameToolWindowContent ToolWindowContent => snakeGameToolWindowContent ?? (snakeGameToolWindowContent = new SnakeGameToolWindowContent());
		SnakeGameToolWindowContent snakeGameToolWindowContent;

		public IEnumerable<ToolWindowContentInfo> ContentInfos {
			get { yield return new ToolWindowContentInfo(SnakeGameToolWindowContent.THE_GUID, SnakeGameToolWindowContent.DEFAULT_LOCATION, 0, false); }
		}

		public ToolWindowContent GetOrCreate(Guid guid) {
			if (guid == SnakeGameToolWindowContent.THE_GUID)
				return ToolWindowContent;
			return null;
		}
	}

	sealed class SnakeGameToolWindowContent : ToolWindowContent {
		public static readonly Guid THE_GUID = new Guid("A1B2C3D4-E5F6-4A5B-8C7D-9E8F7A6B5C4D");
		public const AppToolWindowLocation DEFAULT_LOCATION = AppToolWindowLocation.DefaultHorizontal;

		public override Guid Guid => THE_GUID;
		public override string Title => "Snake Game";

		public override object UIObject => snakeGameControl;

		public override IInputElement FocusedElement => snakeGameControl;

		public override FrameworkElement ZoomElement => snakeGameControl;

		readonly SnakeGameControl snakeGameControl;
		readonly SnakeGameVM snakeGameVM;

		public SnakeGameToolWindowContent() {
			snakeGameControl = new SnakeGameControl();
			snakeGameVM = new SnakeGameVM(snakeGameControl.GameCanvas);
			snakeGameControl.DataContext = snakeGameVM;
		}

		public override void OnVisibilityChanged(ToolWindowContentVisibilityEvent visEvent) {
			switch (visEvent) {
			case ToolWindowContentVisibilityEvent.Added:
				snakeGameVM.IsEnabled = true;
				break;

			case ToolWindowContentVisibilityEvent.Removed:
				snakeGameVM.IsEnabled = false;
				snakeGameVM.Stop();
				break;

			case ToolWindowContentVisibilityEvent.Visible:
				snakeGameVM.IsVisible = true;
				snakeGameVM.Start();
				break;

			case ToolWindowContentVisibilityEvent.Hidden:
				snakeGameVM.IsVisible = false;
				snakeGameVM.Stop();
				break;
			}
		}
	}
}
