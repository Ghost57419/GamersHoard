using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace SeniorDesignProject
{
    public class PlaywrightScraper
    {
        // Checking to see if Chromium is installed
        public async Task InstallChromiumAsync()
        {
            IPlaywright playwright = null;
            IBrowser browser = null;

            try
            {
                playwright = await Playwright.CreateAsync();

                browser = await playwright.Chromium.LaunchAsync(
                    new BrowserTypeLaunchOptions
                    {
                        Headless = true
                    });
                Console.WriteLine("Chromium is already installed.");
            }
            catch (PlaywrightException)
            {
                Debug.WriteLine("Installing Chromium...");
                await Task.Run(() =>
                {
                    Microsoft.Playwright.Program.Main(
                        new string[] { "install", "chromium" }
                    );
                });

                Debug.WriteLine("Chromium installation completed.");
            }
            finally
            {
                if (browser != null)
                {
                    await browser.CloseAsync();
                }

                if (playwright != null)
                {
                    playwright.Dispose();
                }
            }

        }
        public async Task<List<string>> GetProductsAsync(string url)
        {
            await InstallChromiumAsync();

            List<string> products = new List<string>();

            IPlaywright playwright = await Playwright.CreateAsync();
            IBrowser browser = null;

            try
            {
                // Launch Chromium.
                browser = await playwright.Chromium.LaunchAsync(
                    new BrowserTypeLaunchOptions
                    {
                        Headless = false
                    });

                // Create a new browser page.
                IPage page = await browser.NewPageAsync();

                // Navigate to the requested webpage.
                await page.GotoAsync(url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 30000
                });

                // Wait for product containers to appear.
                try
                {
                    await page.WaitForSelectorAsync(
                        ".product-grid-tile-wrapper",
                        new PageWaitForSelectorOptions
                        {
                            Timeout = 10000
                        });
                }
                catch (PlaywrightException)
                {
                    string pageTitle = await page.TitleAsync();
                    string pageText = await page.Locator("body").InnerTextAsync();

                    Debug.WriteLine("Product containers were not found.");
                    Debug.WriteLine("Page title: " + pageTitle);
                    Debug.WriteLine("Page content: " + pageText);

                    return products;
                }

                // Locate all product containers.
                ILocator productElements =
                    page.Locator(".product-grid-tile-wrapper");

                int productCount = await productElements.CountAsync();

                Debug.WriteLine("Products found: " + productCount);

                // Extract the text from each product container.
                for (int i = 0; i < productCount; i++)
                {
                    string productText =
                        await productElements.Nth(i).InnerTextAsync();

                    products.Add(productText);

                    Debug.WriteLine(productText);
                    Debug.WriteLine("----------------------");
                }
            }
            finally
            {
                // Close and dispose of the browser.
                if (browser != null)
                {
                    await browser.DisposeAsync();
                }

                // Dispose of the Playwright instance.
                playwright.Dispose();
            }

            return products;
        }
    }
}
