// HTFFNews by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
#region Using declarations

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization; //CultureInfo
using System.IO; //Path
using System.Linq;
using System.Net; //WebClient/ServicePointManager
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml; //xml
using System.Xml.Linq; //xml linq
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.Gui.SuperDom;
using NinjaTrader.Gui.Tools;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.NinjaScript.DrawingTools;

#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
	#region PropertyOrder
	
		[Gui.CategoryOrder(@"Download Once Weekly!", 0)]
		[Gui.CategoryOrder(@"Settings", 1)]
		[Gui.CategoryOrder(@"Impact", 2)]
		[Gui.CategoryOrder(@"Country", 5)]
		[Gui.CategoryOrder(@"Data Series", 10)]
		[Gui.CategoryOrder(@"Setup", 20)]
		[Gui.CategoryOrder(@"Visual", 30)]
		[Gui.CategoryOrder(@"Plots", 40)]
	
	#endregion
	
	public class HTFFNews : Indicator
	{
		
		#region NewsEvent
			
		    public class NewsEvent
		    {
		        public DateTime Date { get; set; }
		        public string Country { get; set; }
		        public DateTime Time { get; set; }
		        public string Impact { get; set; }
		        public string Previous { get; set; }
		        public string Forecast { get; set; }
		        public string Title { get; set; }
		    }
			
		#endregion	
			
			
		#region Private Variables
			
			bool 							isConfigSet = false;
			IList<NewsEvent>				newsEventListALL;			
			List<NewsEvent> 				newsEventListFiltered;
			
			//OnRender
			int 							chartW 	= 0;
   	       	int 							chartH 	= 0;
       		int 							chartX 	= 0;
       		int 							chartY 	= 0;
			int 							nCnt 	= 0;
			float 							prevX	= 0f;
			DateTime 						dts 	= DateTime.MinValue;
			DateTime 						dte 	= DateTime.MinValue;
			SharpDX.DirectWrite.TextFormat 	labelFormat;
			SharpDX.Vector2 				vecStart;
			SharpDX.Vector2 				vecEnd;
			
		#endregion	
		
		
		#region OnStateChange
		
			protected override void OnStateChange()
			{
				if (State == State.SetDefaults)
				{
					Description						= @"Forex Factory Financial News - Weekly XML Reader - Edge - htech.net";
					Name							= "HTFFNews";
					Calculate						= Calculate.OnBarClose;
					IsOverlay						= true;
					IsAutoScale						= false;
					DisplayInDataBox				= false;
					DrawOnPricePanel				= true;
					PaintPriceMarkers				= false;
					ScaleJustification				= NinjaTrader.Gui.Chart.ScaleJustification.Right;
					IsSuspendedWhileInactive		= true;
					
					ImpactColorHigh 				= new Stroke(System.Windows.Media.Brushes.Red, NinjaTrader.Gui.DashStyleHelper.Dash, 3f, 100);		
					ImpactColorMid 					= new Stroke(System.Windows.Media.Brushes.Yellow, NinjaTrader.Gui.DashStyleHelper.Dash, 2f, 100);		
					ImpactColorLow 					= new Stroke(System.Windows.Media.Brushes.White, NinjaTrader.Gui.DashStyleHelper.Dash, 1f, 100);
					LabelFont			 			= new NinjaTrader.Gui.Tools.SimpleFont("Arial", 14) { Size = 14, Bold = true };
						
					IsTodayOnly						= false;	//Show Today Only
					IsDrawNews						= true;		//Draw Filtered News Lines
					IsLabelNews						= true;		//Label Filtered News Lines
					IsPrintDebug					= true;		//Print Filtered News to OutputWindow
					IsForceDownload					= false;	//Force Download of Weekly XML News
						
					CALL							= false; 	//Show Country All
					CAUD							= false; 	//Show Country CAUD
					CCAD							= false; 	//Show Country CCAD
					CCHF							= false; 	//Show Country CCHF
					CCNY							= false; 	//Show Country CCNY
					CEUR							= false; 	//Show Country CEUR
					CGBP							= false; 	//Show Country CGBP
					CJPY							= false; 	//Show Country CJPY
					CNZD							= false; 	//Show Country CNZD
					CUSD							= true; 	//Show Country USA
						
					IALL							= false;	//Show Impact All
					IHGH							= true;		//Show Impact High
					IMID							= true;		//Show Impact Mid
					ILOW							= true;		//Show Impact Low
				}
				else if (State == State.Configure)
				{
					isConfigSet = true;
					labelFormat = LabelFont.ToDirectWriteTextFormat();
					labelFormat.TextAlignment = SharpDX.DirectWrite.TextAlignment.Leading;
					vecStart = new SharpDX.Vector2(0,0);
					vecEnd = new SharpDX.Vector2(0,0);
				}
				else if (State == State.DataLoaded)
				{
					if(!isConfigSet || ChartControl == null) return;
					
					string error;
					newsEventListALL = NewsEventListAll(IsForceDownload, out error);
					if(error != null) Print(error);
					if(IsDrawNews || IsLabelNews || IsPrintDebug) GetSelectedNews(IsDrawNews, IsTodayOnly);
					IsForceDownload = false;
				}	
				else if (State == State.Terminated)
				{
					if(!isConfigSet) return;
				
					if(labelFormat != null)
					{
						labelFormat.Dispose();
						labelFormat = null;
					}
				}	
			}
		
		#endregion

		
		#region OnBarUpdate

			protected override void OnBarUpdate() { }
		
		#endregion
			
		
		#region OnRenderTargetChanged
		
			public override void OnRenderTargetChanged()
			{
                if (RenderTarget != null)
				{
					ImpactColorHigh.RenderTarget = RenderTarget; 
					ImpactColorMid.RenderTarget = RenderTarget; 	
					ImpactColorLow.RenderTarget = RenderTarget; 	
				}
			}
		
		#endregion

			
		#region OnRender
			
	   		protected override void OnRender(ChartControl chartControl, ChartScale chartScale)
        	{
				#region SafteyCheck

					if(!IsLabelNews || IsInHitTest || ChartPanel == null || RenderTarget == null || newsEventListFiltered.IsNullOrEmpty()) return; 
		            base.OnRender(chartControl, chartScale);
						
				#endregion
					
				#region Variables

					chartW 	= ChartPanel.W;
   		        	chartH 	= ChartPanel.H;
            		chartX 	= ChartPanel.X;
            		chartY 	= ChartPanel.Y;
					prevX 	= 0f;
					nCnt 	= 0;
					dts 	= chartControl.GetTimeByX(chartX);
					dte 	= chartControl.GetTimeByX(chartX + chartW);	// panel's right edge
					
				#endregion
					
				#region Draw Lines/Labels	
					
					foreach(NewsEvent ne in newsEventListFiltered.Where(x => x.Time >= dts && x.Time <= dte).ToList())
					{
						using(SharpDX.DirectWrite.TextLayout textLayout = new SharpDX.DirectWrite.TextLayout(Core.Globals.DirectWriteFactory, ne.Title, labelFormat, 500f, labelFormat.FontSize))
						{
							vecStart.X = vecEnd.X = chartControl.GetXByTime(ne.Time);
							vecStart.Y = chartY + chartH - 5f;	// panel's bottom, wherever the panel sits
							vecEnd.Y = chartY;

							if(prevX != vecStart.X) { prevX = vecStart.X; nCnt = 1;}
							else nCnt++;  
							
							if(IsDrawNews && nCnt == 1) RenderTarget.DrawLine(vecStart, vecEnd, GetStroke(ne.Impact).BrushDX, GetStroke(ne.Impact).Width, GetStroke(ne.Impact).StrokeStyle);

							SharpDX.Matrix3x2 sm = RenderTarget.Transform;
							SharpDX.Vector2 startVecR = new SharpDX.Vector2(vecStart.X - (textLayout.Metrics.Height * nCnt), vecStart.Y);
							RenderTarget.Transform	= SharpDX.Matrix3x2.Rotation(NinjaTrader.NinjaScript.DrawingTools.DrawingTool.MathHelper.DegreesToRadians(-90), startVecR);
							RenderTarget.DrawTextLayout(startVecR, textLayout, GetStroke(ne.Impact).BrushDX);
							RenderTarget.Transform	= sm;
						}							
					}
				
				#endregion	
			}
			
			#region GetStroke
				
				private Stroke GetStroke(string impact)
				{
					switch (impact)
					{
						case "High":	return ImpactColorHigh;
						case "Mid":		return ImpactColorMid;
						default:		return ImpactColorLow;
					}
				}
				
			#endregion	
			
		#endregion	
			
		
		#region Helpers
				
			#region NewsEventsListAll

				// The feed covers one week, Sunday to Saturday.
				private const string FeedUri = @"https://nfs.faireconomy.media/ff_calendar_thisweek.xml";

		        public static IList<NewsEvent> NewsEventListAll(bool isForce, out string error)
		        {
					error = null;
		            var result = new List<NewsEvent>();
					// Cached in the Windows temporary folder, for example C:\Users\<you>\AppData\Local\Temp\ff_calendar_thisweek.xml
		            string xmlFilePath = Path.Combine(Path.GetTempPath(), @"ff_calendar_thisweek.xml");

					// Download again when the cached file holds no event from this week on, judged by its contents,
					// not by when it was saved: the feed switches weeks on its own clock, which can lag the trader's.
					// At most one attempt an hour, so loading several charts never hammers the feed.
					DateTime weekStart = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
					bool isStale = !File.Exists(xmlFilePath)
						|| (File.GetLastWriteTime(xmlFilePath) < DateTime.Now.AddHours(-1) && !HasEventsFrom(xmlFilePath, weekStart));

					if (isForce || isStale)
					{
						string downloadError = Download(xmlFilePath);
						if (downloadError != null)
						{
							if (!File.Exists(xmlFilePath)) { error = downloadError; return result; }
							error = downloadError + " Using the cached file.";
						}
					}

		            try
		            {
		                var xmlDoc = new XmlDocument();
		                xmlDoc.Load(xmlFilePath);

		                foreach (XmlNode node in xmlDoc.SelectNodes("/weeklyevents/event"))
		                {
							NewsEvent newsEvent = Parse(node);
							if (newsEvent != null) result.Add(newsEvent);
		                }
		            }
		            catch (Exception e) { error = "HTFFNews: could not read the calendar file: " + e.Message; }

		            return result;
		        }

				// True when the cached file lists at least one event dated on or after the given day.
				private static bool HasEventsFrom(string xmlFilePath, DateTime day)
				{
					try
					{
						var xmlDoc = new XmlDocument();
						xmlDoc.Load(xmlFilePath);
						foreach (XmlNode node in xmlDoc.SelectNodes("/weeklyevents/event"))
						{
							DateTime date;
							if (DateTime.TryParseExact(GetSingleNode(node, "date"), "MM-dd-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
								&& date >= day.Date)
								return true;
						}
					}
					catch { }
					return false;
				}

				// Downloads to a temporary file, checks it is a calendar, and only then replaces the cache,
				// so a failed or partial download keeps the previous file. Gives up after about 15 seconds
				// without a response.
				private static string Download(string xmlFilePath)
				{
					string tempPath = xmlFilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
					try
					{
						ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; // the feed needs TLS 1.2
						HttpWebRequest request = (HttpWebRequest)WebRequest.Create(FeedUri);
						request.Timeout = 15000;
						request.ReadWriteTimeout = 15000;
						using (WebResponse response = request.GetResponse())
						using (Stream input = response.GetResponseStream())
						using (FileStream output = File.Create(tempPath))
							input.CopyTo(output);

						var check = new XmlDocument();
						check.Load(tempPath);
						if (check.SelectSingleNode("/weeklyevents") == null)
							return "HTFFNews: the download was not a calendar file.";

						File.Copy(tempPath, xmlFilePath, true);
						return null;
					}
					catch (Exception e) { return "HTFFNews: the calendar download failed: " + e.Message; }
					finally
					{
						try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
					}
				}

				// Returns null for an event without a clock time ("All Day", "Tentative" or blank); those are skipped.
		        private static NewsEvent Parse(XmlNode node)
		        {
		            string dateTxt = GetSingleNode(node, "date").Replace("-", " ");
		            string timeTxt = GetSingleNode(node, "time").Replace("am", " AM").Replace("pm", " PM");

					DateTime utc;
					if (!DateTime.TryParseExact(dateTxt + " " + timeTxt, "MM dd yyyy h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out utc))
						return null;

					// The feed's times are UTC. Convert each on its own date into NinjaTrader's time zone setting,
					// the zone the chart's bar times use, so clock changes during the week come out right.
					DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Core.Globals.GeneralOptions.TimeZoneInfo);

		            return new NewsEvent
		            {
		                Title       = GetSingleNode(node, "title"),
		                Country     = GetSingleNode(node, "country"),
		                Impact      = GetSingleNode(node, "impact").Replace("Medium", "Mid"),
		                Forecast    = GetSingleNode(node, "forecast"),
		                Previous    = GetSingleNode(node, "previous"),
						Date		= local,
						Time		= local
		            };
		        }

		        private static string GetSingleNode(XmlNode root, string tag)
		        {
		            var node = root.SelectSingleNode(tag);
		            if (node == null || node.InnerText == null) return "";
		            return node.InnerText;
		        }

			#endregion


			#region GetSelectedNews | newsEventListFilered

				void GetSelectedNews(bool isDraw = true, bool isTodayOnly = false)
				{
					if(isDraw) RemoveDrawObjects();
					if(newsEventListFiltered == null) newsEventListFiltered = new List<NewsEvent>();
					else newsEventListFiltered.Clear();

					foreach(NewsEvent ne in newsEventListALL.ToList())
					{
						// Today by full date, in NinjaTrader's time zone.
	                    if(isTodayOnly && ne.Time.Date != Core.Globals.Now.Date) continue;

						if(!IALL)
						{
							if(ne.Impact == "High") 	{ if(!IHGH) continue; }
							else if(ne.Impact == "Mid") { if(!IMID) continue; }
							else if(ne.Impact == "Low") { if(!ILOW) continue; }
							else continue;	// other timed entries (such as Non-Economic) only with Show All Impact
						}

						if(!CALL)
						{
							if(!CUSD && ne.Country.Contains("USD")) continue;
							if(!CAUD && ne.Country.Contains("AUD")) continue;
							if(!CEUR && ne.Country.Contains("EUR")) continue;
							if(!CGBP && ne.Country.Contains("GBP")) continue;
							if(!CJPY && ne.Country.Contains("JPY")) continue;
							if(!CCHF && ne.Country.Contains("CHF")) continue;
							if(!CCAD && ne.Country.Contains("CAD")) continue;
							if(!CNZD && ne.Country.Contains("NZD")) continue;
							if(!CCNY && ne.Country.Contains("CNY")) continue;
						}

						if(IsPrintDebug) Print(ne.Date.ToString("ddd") + "\t\t" + ne.Country + "\t\t" + ne.Impact + "\t\t" + ne.Date.ToString("HH:mm") + "\t\t" + ne.Title + "\t\t" + ne.Previous + "\t\t" + ne.Forecast);

						newsEventListFiltered.Add(ne);

						// With labels off, NinjaTrader's own vertical lines mark the events. Each needs its own tag:
						// the same title can appear twice in a week or for two currencies.
						if(isDraw && !IsLabelNews)
						{
							string tag = "HTFFNews_" + ne.Country + "_" + ne.Time.Ticks + "_" + ne.Title;
							Stroke stroke = GetStroke(ne.Impact);
							VerticalLine tvl = Draw.VerticalLine(this, tag, ne.Date, stroke.Brush, stroke.DashStyleHelper, (int) stroke.Width);
							tvl.ZOrder = ne.Impact == "High" ? -10 : ne.Impact == "Mid" ? -20 : -30;
						}
					}
				}

			#endregion
				
		#endregion
				
				
		#region Public Properties
				
			#region Settings

				[Display(Name="Force XML Download", Description=@"Force Re-Download of XML News File | Download Only Once Weekly!", Order=0, GroupName="Download Once Weekly!")]
				public bool IsForceDownload { get; set; }
				
				[Display(Name="Draw News", Description=@"Draw News Times", Order=2, GroupName="Settings")]
				public bool IsDrawNews { get; set; }
				
				[Display(Name="Label News", Description=@"Show News Labels", Order=3, GroupName="Settings")]
				public bool IsLabelNews { get; set; }
				
				[Display(Name="Print News", Description=@"Print Filtered News to Output Window", Order=4, GroupName="Settings")]
				public bool IsPrintDebug { get; set; }
				
			#endregion	
				

			#region Impact
				
				[Display(Name="Today Only", Description=@"Today Only", Order=0, GroupName="Impact")]
				public bool IsTodayOnly { get; set; }
			
				[Display(Name="Show All Impact", Description=@"Show All Impact", Order=1, GroupName="Impact")]
				public bool IALL { get; set; }
				
				[Display(Name="Show High Impact", Description=@"Show High Impact News", Order=2, GroupName="Impact")]
				public bool IHGH { get; set; }

				[Display(Name="Show Mid Impact", Description=@"Show Mid Impact News", Order=3, GroupName="Impact")]
				public bool IMID { get; set; }
				
				[Display(Name="Show Low Impact", Description=@"Show Low Impact News", Order=4, GroupName="Impact")]
				public bool ILOW { get; set; }
				
				[Display(Name="ImpactColorHigh", Description=@"ImpactColorHigh", Order=10, GroupName="Impact")]
				public Stroke ImpactColorHigh { get; set; }
			
				[Display(Name="ImpactColorMid", Description=@"ImpactColorMid", Order=11, GroupName="Impact")]
				public Stroke ImpactColorMid { get; set; }
			
				[Display(Name="ImpactColorLow", Description=@"ImpactColorLow", Order=12, GroupName="Impact")]
				public Stroke ImpactColorLow { get; set; }
				
				[Display(Name="News Label Font", Description=@"Font for News Label", Order=15, GroupName="Impact")]
				public SimpleFont LabelFont { get; set; }
				
			
			#endregion

			
			#region Country
			
				[Display(Name="Show All", Description=@"Show All", Order=0, GroupName="Country")]
				public bool CALL { get; set; }
				
				[Display(Name="Show USD", Description=@"Show USD", Order=1, GroupName="Country")]
				public bool CUSD { get; set; }

				[Display(Name="Show AUD", Description=@"Show AUD", Order=6, GroupName="Country")]
				public bool CAUD { get; set; }
				
				[Display(Name="Show CAD", Description=@"Show CAD", Order=7, GroupName="Country")]
				public bool CCAD { get; set; }
				
				[Display(Name="Show CHF", Description=@"Show CHF", Order=8, GroupName="Country")]
				public bool CCHF { get; set; }
				
				[Display(Name="Show CNY", Description=@"Show CNY", Order=9, GroupName="Country")]
				public bool CCNY { get; set; }
				
				[Display(Name="Show EUR", Description=@"Show EUR", Order=10, GroupName="Country")]
				public bool CEUR { get; set; }
				
				[Display(Name="Show GBP", Description=@"Show GBP", Order=11, GroupName="Country")]
				public bool CGBP { get; set; }
				
				[Display(Name="Show JPY", Description=@"Show JPY", Order=12, GroupName="Country")]
				public bool CJPY { get; set; }
				
				[Display(Name="Show NZD", Description=@"Show NZD", Order=13, GroupName="Country")]
				public bool CNZD { get; set; }
				
			#endregion		
				
		#endregion
		
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTFFNews[] cacheHTFFNews;
		public HTFFNews HTFFNews()
		{
			return HTFFNews(Input);
		}

		public HTFFNews HTFFNews(ISeries<double> input)
		{
			if (cacheHTFFNews != null)
				for (int idx = 0; idx < cacheHTFFNews.Length; idx++)
					if (cacheHTFFNews[idx] != null &&  cacheHTFFNews[idx].EqualsInput(input))
						return cacheHTFFNews[idx];
			return CacheIndicator<HTFFNews>(new HTFFNews(), input, ref cacheHTFFNews);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTFFNews HTFFNews()
		{
			return indicator.HTFFNews(Input);
		}

		public Indicators.HTFFNews HTFFNews(ISeries<double> input )
		{
			return indicator.HTFFNews(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTFFNews HTFFNews()
		{
			return indicator.HTFFNews(Input);
		}

		public Indicators.HTFFNews HTFFNews(ISeries<double> input )
		{
			return indicator.HTFFNews(input);
		}
	}
}

#endregion
