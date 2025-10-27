# I-City Map

A comprehensive document management system for I-City New Cairo project contracts, built with Windows Forms and .NET 9.0.

## Overview

I-City Map is a Windows desktop application designed to streamline document access and management for construction project contracts. The application provides an intuitive interface for navigating contract folders, accessing various document types, and maintaining organized project documentation.

## Features

### Contract Management
- **Contract Selection**: Browse and select from available project contracts
- **Search Functionality**: Quickly find contracts using the search box
- **Real-time Monitoring**: Automatic detection of new contracts and folder changes
- **Natural Sorting**: Contracts are sorted naturally (handling numbers within names correctly)

### Document Access
- **Three Main Paths**:
  - **Log**: Access Excel log files for specific items
  - **Scan**: Open scanned document folders
  - **Soft Copy**: Access digital document folders
- **Item Selection**: Choose from 22 predefined document types including:
  - Shop Drawings, As Built, Transmittals
  - RFI, RFA, Material Submittals
  - NCR, CPR, Daily Reports, and more

### User Interface
- **Responsive Design**: Adapts to different screen sizes automatically
- **Zoom Control**: Use Ctrl + mouse wheel to zoom contract buttons
- **Visual Feedback**: Color-coded buttons and borders indicate availability
- **Help System**: Built-in help accessible via the "?" button

### Technical Features
- **File System Watcher**: Monitors contract folder changes in real-time
- **Performance Optimization**: Debounced search and throttled resize events
- **Error Handling**: Graceful handling of missing folders and files
- **Cross-Platform Path Opening**: Supports Windows Explorer, macOS Finder, and Linux file managers

## System Requirements

- **Operating System**: Windows 10 or later
- **Framework**: .NET 9.0 Runtime
- **Memory**: Minimum 512MB RAM
- **Storage**: 50MB free space

## Installation

1. **Prerequisites**:
   - Install .NET 9.0 Runtime from [Microsoft's official website](https://dotnet.microsoft.com/download/dotnet/9.0)

2. **Download**:
   - Download the latest release from the releases page
   - Extract the ZIP file to your desired location

3. **Configuration**:
   - For development/testing, it uses: `D:\Mountain view\Projects\1-New Cairo(East Cairo)\I CITY NEW CAIRO\DMC`

4. **First Run**:
   - Launch `ICityMap.exe`
   - The application will automatically create required subfolders for contracts

## Usage

### Getting Started
1. Launch the application
2. The main interface displays available contracts
3. Use the search box to filter contracts if needed

### Selecting Documents
1. **Choose a Contract**: Click on any contract button to select it
2. **Select an Item**: Click on an item type from the right panel (e.g., "1-Shop dwg")
3. **Access Documents**: Use the Log, Scan, or Soft Copy buttons to open respective folders/files

### Navigation Tips
- **Deselect**: Click the "×" button next to contract or item names to clear selection
- **Zoom**: Hold Ctrl and use mouse wheel to resize contract buttons
- **Search**: Type in the search box to filter visible contracts
- **Help**: Click the "?" button in the bottom-right corner for detailed instructions

## Project Structure

```
I-City Map/
├── Program.cs              # Application entry point
├── BaseForm.cs             # Base form with icon handling
├── ContractsForm.cs        # Main application form
├── ICityMap.csproj         # Project configuration
├── logo.ico                # Application icon
├── logo.png                # Alternative icon format
├── TODO.md                 # Development tasks
├── README.md               # This file
└── bin/                    # Build output
    └── Debug/
        └── net9.0-windows/
```

## Development

### Prerequisites
- Visual Studio 2022 or later
- .NET 9.0 SDK
- Windows Forms workload

### Building from Source
1. Clone or download the source code
2. Open `ICityMap.csproj` in Visual Studio
3. Build the solution (F6 or Build > Build Solution)
4. Run the application (F5 or Debug > Start Debugging)

### Key Classes

#### ContractsForm
The main form handling all UI interactions:
- Contract loading and display
- Item selection management
- Path resolution and opening
- Responsive layout updates

#### BaseForm
Base class providing:
- Application icon loading
- Fallback icon handling

### Folder Structure Expectations
Each contract folder should contain:
- `soft copy/` - Digital documents
- `scan/` - Scanned documents
- `Logs/` - Excel log files

## Architecture

### Design Patterns
- **Observer Pattern**: File system watcher for real-time updates
- **Strategy Pattern**: Different path opening strategies for various OS
- **Factory Pattern**: Dynamic button creation for contracts and items

### Performance Optimizations
- Debounced search input (300ms delay)
- Throttled resize events (100ms delay)
- Cached contract folder lists
- Double buffering for smooth UI rendering

## Troubleshooting

### Common Issues

**Contracts not loading**:
- Verify network path accessibility
- Check folder permissions
- Ensure the path exists and contains subfolders

**Buttons not working**:
- Yellow border indicates unavailable path
- Check if contract and item are selected
- Verify folder structure matches expectations

**Performance issues**:
- Reduce contract count or use search filtering
- Close other applications to free memory
- Ensure sufficient RAM (minimum 512MB)

**Icon not displaying**:
- Verify `logo.ico` and `logo.png` are in the application directory
- Check file permissions
- Application will use default icon as fallback

### Logs and Debugging
- Application uses standard Windows Forms error handling
- Errors are displayed via MessageBox dialogs
- Check Windows Event Viewer for system-level errors

## License

This project is proprietary software developed for internal use.

## Developer

**Ahmed Hamdy**

*Developed for I-City New Cairo project document management needs.*
