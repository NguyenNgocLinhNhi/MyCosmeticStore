using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Web;
using System.Web.Routing;

namespace SkinLab.Extensions
{
    public static class RouteExtensions
    {
        public static RouteValueDictionary ToRouteDictionary(this NameValueCollection collection)
        {
            var routeValueDictionary = new RouteValueDictionary();

            foreach (string key in collection.AllKeys)
            {
                if (key != null)
                {
                    routeValueDictionary.Add(key, collection[key]);
                }
            }

            return routeValueDictionary;
        }
    }
}