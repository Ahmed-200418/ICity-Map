using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ICityMap
{
    public class BaseForm : Form
    {
        public BaseForm()
        {
            SetApplicationIcon();
        }

        private void SetApplicationIcon()
        {
            try
            {
                // Try to load the custom icon from logo.ico
                string iconPath = Path.Combine(Application.StartupPath, "logo.ico");

                if (File.Exists(iconPath))
                {
                    try
                    {
                        this.Icon = new Icon(iconPath);
                    }
                    catch (Exception ex)
                    {
                        // Try loading as PNG if ICO fails
                        string pngPath = Path.Combine(Application.StartupPath, "logo.png");
                        if (File.Exists(pngPath))
                        {
                            try
                            {
                                using (var bitmap = new Bitmap(pngPath))
                                {
                                    this.Icon = Icon.FromHandle(bitmap.GetHicon());
                                }
                            }
                            catch
                            {
                                MessageBox.Show($"Error loading icon files. Using default icon.", "Icon Load Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                            }
                        }
                        else
                        {
                            MessageBox.Show($"Error loading icon file: {ex.Message}\nUsing default icon.", "Icon Load Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                        }
                    }
                }
                else
                {
                    // Fallback: Try to extract icon from the executable
                    try
                    {
                        this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    }
                    catch
                    {
                        // If all else fails, use the default system icon
                        // Note: In some cases, this might not set an icon, but it's better than crashing
                        MessageBox.Show("Warning: Could not load application icon. Using default icon.", "Icon Load Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle any unexpected errors during icon loading
                MessageBox.Show($"Error loading application icon: {ex.Message}\nUsing default icon.", "Icon Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                // Attempt to use default icon
                try
                {
                    this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
                catch
                {
                    // Silently fail if even the default icon can't be loaded
                }
            }
        }
    }
}
