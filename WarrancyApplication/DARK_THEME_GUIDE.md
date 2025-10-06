# Dark Theme Color Guide

## Overview
The app now uses a comprehensive dark theme with excellent contrast between blacks and greys that's easy on the eyes.

## Color Palette

### Primary Colors
- **Primary**: `#2C2C2C` - Main dark grey
- **PrimaryDark**: `#1A1A1A` - Darker variant
- **Secondary**: `#404040` - Medium grey
- **Tertiary**: `#666666` - Light grey

### Accent Colors
- **Accent**: `#007ACC` - Primary blue accent
- **AccentLight**: `#4A9EDB` - Lighter blue for dark theme
- **AccentDark**: `#005A9E` - Darker blue for pressed states

### Dark Theme Surfaces
- **DarkSurface**: `#121212` - Main background
- **DarkSurfaceVariant**: `#1E1E1E` - Alternative surface
- **DarkBackground**: `#0A0A0A` - Deepest background
- **DarkCard**: `#1F1F1F` - Card backgrounds

### Grey Scale (Enhanced Contrast)
- **Gray50**: `#FAFAFA` - Almost white
- **Gray100**: `#F5F5F5` - Very light grey
- **Gray200**: `#E5E5E5` - Light grey
- **Gray300**: `#D4D4D4` - 
- **Gray400**: `#A3A3A3` - 
- **Gray500**: `#737373` - Medium grey
- **Gray600**: `#525252` - 
- **Gray700**: `#404040` - 
- **Gray800**: `#262626` - 
- **Gray850**: `#1F1F1F` - Card color
- **Gray900**: `#171717` - Very dark
- **Gray950**: `#0A0A0A` - Almost black

### Status Colors
- **Success**: `#22C55E` - Green for success states
- **Warning**: `#F59E0B` - Orange for warnings
- **Error**: `#EF4444` - Red for errors
- **Info**: `#3B82F6` - Blue for information

## Typography Styles

### Available Label Styles
- `HeadlineLarge` - 32pt, Bold, for main headings
- `Headline` - 24pt, Bold, for section headers
- `SubHeadline` - 20pt, Bold, for subsection headers
- `Title` - 16pt, Bold, for card titles
- `Body` - 14pt, Regular, for body text
- `Caption` - 12pt, Regular, for captions and metadata

## Button Styles

### Available Button Styles
- Default Button - Dark grey with white text
- `PrimaryButton` - Blue accent with white text, rounded corners
- `SecondaryButton` - Light grey background, adaptable text color

## Theme Support
All colors support both Light and Dark themes using `AppThemeBinding`:
```xml
TextColor="{AppThemeBinding Light={StaticResource Gray900}, Dark={StaticResource Gray100}}"
```

## Usage Examples

### Using Typography Styles
```xml
<Label Text="Main Title" Style="{StaticResource Headline}" />
<Label Text="Description" Style="{StaticResource Body}" />
<Label Text="Metadata" Style="{StaticResource Caption}" />
```

### Using Button Styles
```xml
<Button Text="Primary Action" Style="{StaticResource PrimaryButton}" />
<Button Text="Secondary Action" Style="{StaticResource SecondaryButton}" />
```

### Using Card Style
```xml
<Border Style="{StaticResource Card}">
    <StackLayout>
        <!-- Card content -->
    </StackLayout>
</Border>
```

## Benefits
- **High Contrast**: Excellent readability in both light and dark modes
- **Consistent**: All UI elements follow the same color system
- **Accessible**: Colors chosen for optimal contrast ratios
- **Maintainable**: Centralized color definitions make updates easy
- **Theme Aware**: Automatically adapts to system theme preferences