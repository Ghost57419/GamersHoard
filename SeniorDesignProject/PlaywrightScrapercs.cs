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
        public async Task<List<GameStopData>> GetProductsAsync(string url)
        {
            bool hasNextPage = true;

            await InstallChromiumAsync();

            // Store GameStop product information.
            List<GameStopData> products = new List<GameStopData>();

            IPlaywright playwright = await Playwright.CreateAsync();
            IBrowser browser = null;

            try
            {
                // Launch Chromium.
                browser = await playwright.Chromium.LaunchAsync(
                    new BrowserTypeLaunchOptions
                    {
                        Headless = true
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

                // Retrieve products from each page.
                while (hasNextPage)
                {
                    // Locate all product containers.
                    ILocator productElements =
                        page.Locator(".product-tile");

                    int productCount =
                        await productElements.CountAsync();

                    // Extract information from each product container.
                    for (int i = 0; i < productCount; i++)
                    {
                        ILocator product = productElements.Nth(i);

                        string title = await product.GetAttributeAsync(
                            "data-cnstrc-item-name");

                        string price = await product.GetAttributeAsync(
                            "data-cnstrc-item-price");

                        // Create a GameStopData object.
                        GameStopData game = new GameStopData();

                        game.GameSName = title;

                        if (decimal.TryParse(price, out decimal parsedPrice))
                        {
                            game.GameSPrice = parsedPrice;
                        }

                        // Display retrieved information.
                        Console.WriteLine("Title: " + game.GameSName);
                        Console.WriteLine("Price: $" + game.GameSPrice);
                        Console.WriteLine("----------------------");

                        // Add product to the list.
                        products.Add(game);
                    }

                    // Locate the Next page link.
                    ILocator nextButton =
                        page.Locator("[data-test-id='link-right-arrow']");

                    if (await nextButton.CountAsync() == 0)
                    {
                        hasNextPage = false;
                    }
                    else
                    {
                        string nextUrl =
                            await nextButton.GetAttributeAsync("href");

                        if (string.IsNullOrEmpty(nextUrl))
                        {
                            hasNextPage = false;
                        }
                        else
                        {
                            await page.GotoAsync(nextUrl, new PageGotoOptions
                            {
                                WaitUntil = WaitUntilState.DOMContentLoaded,
                                Timeout = 30000
                            });

                            await page.WaitForSelectorAsync(
                                ".product-grid-tile-wrapper .product-tile");
                        }
                    }
                }
            }
            finally
            {
                // Close and dispose of the browser.
                if (browser != null)
                {
                    await browser.CloseAsync();
                }

                // Dispose of the Playwright instance.
                playwright.Dispose();
            }

            return products;
        }
    }
}
